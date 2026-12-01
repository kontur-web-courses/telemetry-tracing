# telemetry-tracing
Блок по трассировкам

## 1. Подготовка приложения
В нашем приложении уже всё готово, чтобы отсылать трассировки, генерируемые при запросах.

Чтобы посмотреть, как они подключаются, обрати внимание на `OpenTelemetryExtensions.cs`. В этот раз мы будем использовать OpenTelemetry SDK, который, вообще, можно использовать и для логов с метриками.

Обрати внимание на метод AddSource - для автосгенерированных спанов он нам не нужен, но нужен для спанов, создаваемых вручную, впоследствии мы им воспользуемся.

Запусти приложение, пообновляй страницу. Так как мы подключили `AddConsoleExporter`, то в консоли приложения должна появиться информация о спанах.

## 2. Jaeger
В качестве сборщика спанов мы будем использовать Jaeger. До появления OpenTelemetry SDK он был #1 для отправки трассировок в .NET, сейчас же предпочтительнее использовать Otel, а Jaeger можно оставить как сборщик.

Со стороны приложения тоже всё настроено (`AddOtlpExporter`), запустим Jaeger. Проще всего воспользоваться одним из его Docker-образов, который включает всё, что нужно:

```bash
docker run --rm --name jaeger \           
-p 5778:5778 \
-p 16686:16686 \
-p 4317:4317 \
-p 4318:4318 \
-p 14250:14250 \
-p 14268:14268 \
-p 9411:9411 \
jaegertracing/jaeger:2.3.0 \
--set receivers.otlp.protocols.http.endpoint=0.0.0.0:4318 \
--set receivers.otlp.protocols.grpc.endpoint=0.0.0.0:4317
```

Версию можно выбрать свою (главное - в пределах второй мажорной), если не будет работать команда (например, может ругаться на параметр `-p`), воспользуйся этой версией:

```bash
docker run --rm --name jaeger -p 5778:5778 -p 16686:16686 -p 4317:4317 -p 4318:4318 -p 14250:14250 -p 14268:14268 -p 9411:9411 jaegertracing/jaeger:2.3.0 --set receivers.otlp.protocols.http.endpoint=0.0.0.0:4318 --set receivers.otlp.protocols.grpc.endpoint=0.0.0.0:4317
```

Теперь открой в браузере http://localhost:16686, открой приложение, выполни несколько запросов и нажми на кнопку `Search`. Посмотри, как выглядят трассировки в UI, поизучай данные, теги. Найди `CorrelationId` или `TraceId`.

Приложение отправляет данные по OTLP на адрес `OTEL_EXPORTER_OTLP_ENDPOINT`. Для локального Jaeger 2 по умолчанию используется `http://localhost:4317` (gRPC); если переменная задана, OpenTelemetry SDK применит её. В PowerShell адрес можно задать перед запуском:

```powershell
$env:OTEL_EXPORTER_OTLP_ENDPOINT = "http://localhost:4317"
dotnet run --project tracing-test-service
```

## 3. Кастомные спаны и теги
В .NET главный способ использовать кастомные спаны и теги — `Activity`, создаваемый с помощью `ActivitySource`. Правило хорошего тона - использовать один инстанс `ActivitySource` на приложение (но иногда может понадобиться несколько таких, для этого приходится писать обёртки). Есть ещё `ITracingProvider`, но с ним всё сложнее. В обычном случае всё просто: создаём `ActivitySource` через `new ActivitySource("MySource")` (опционально можно указать версию), создаём `Activity` через `using (var activity = source.StartActivity())` (или `using var`), оборачиваем в этот блок нужный нам кусок кода, опционально добавляем теги через `activity?.SetTag("key", "value")` (обрати внимание - `activity` может быть `null`!), можно ещё выполнить `activity?.Stop()`... но не с OpenTelemetry SDK. Причина на скрине (подробнее [здесь](https://github.com/open-telemetry/opentelemetry-dotnet/tree/main/src/OpenTelemetry.Api#introduction-to-opentelemetry-net-tracing-api)).

![alt text](image.png)

По умолчанию OpenTelemetry SDK не регистрирует никаких `ActivitySource` и `ActivityListener`'ов, поэтому и получаем `null`. Чтобы это исправить, и нужно использовать `AddSource("name")` в конфигурации трассировки.

В примере это сделано в обработчике `/work`: `ActivitySource` и `SomeWorker` внедряются через параметры, код обёрнут в `using var activity = activitySource.StartActivity("HelloWorld")`, а к спану добавлены теги. У `Activity` может не быть слушателя, поэтому теги задаются через `activity?.SetTag(...)`.

Запусти приложение и вызови `http://localhost:5122/work` (или HTTPS URL из `launchSettings.json`). В Jaeger найди трассу по сервису `tracing-test-service`: в ней будут серверный ASP.NET Core спан и дочерний `HelloWorld`.

## 3. Otel
### 3.1. Отправка в трубу
Трассировки, метрики и логи настроены в `OpenTelemetryExtensions.cs` через `WithTracing()`, `WithMetrics()` и `WithLogging()`. По умолчанию данные уходят на локальный OTLP gRPC endpoint Jaeger. Чтобы отправить их в общий сервис, задай `OTEL_EXPORTER_OTLP_ENDPOINT` и остальные переменные подключения, которые выданы для учебной «трубы», затем запусти приложение и вызови `/work`. Секреты и индивидуальные адреса не хранятся в исходниках. Посмотреть данные можно на https://fiit-backend-telemetry.duckdns.org.

### 3.2. Интеграция разных видом телеметрии
Маршрут `/work` увеличивает метрику `tracing_test_service.work.requests` и пишет структурированный лог с `TraceId`. Сделай несколько запросов, найди лог по `TraceId`, затем открой трассировку с тем же идентификатором. Метрики собираются из ASP.NET Core и из зарегистрированного `Meter`.
