# GreenhouseIoT — интеллектуальная система управления теплицей

Прототип IoT-системы промышленной (точнее — агро-) автоматизации: датчики →
контроллер → протокол передачи данных → сервер с базой данных →
визуализация → интеллектуальный анализ. Тема из списка СРС4 (№3).

Реального ESP32 и датчиков под рукой нет, поэтому «железо» честно
симулируется программно — но вся архитектура (слои, интерфейсы, протокол
поверх сокетов) написана именно так, как если бы на другом конце провода
был настоящий контроллер. Переход на реальный ESP32 — это замена одного
класса (`TcpDeviceClient`), а не переписывание проекта.

## Структура решения

```
GreenhouseIoT/
├── src/
│   ├── GreenhouseIoT.Domain/          сущности, интерфейсы, абстрактные классы, исключения
│   ├── GreenhouseIoT.Core/            датчики/актуаторы, стратегии, DecisionEngine,
│   │                                   репозитории (JSON + опционально SQLite), TCP-протокол
│   ├── GreenhouseIoT.DeviceSimulator/ консольное приложение — играет роль ESP32
│   ├── GreenhouseIoT.App/             WinForms: дашборд, сервер, CRUD порогов
│   └── GreenhouseIoT.Tests/           юнит-тесты (xUnit)
├── docs/
│   └── uml-class-diagram.png          диаграмма классов
└── README.md
```

## Как собрать и запустить (нужен .NET 8 SDK + Windows для GreenhouseIoT.App)

Решение без `.sln`-файла специально — чтобы ничего не сломалось при
генерации вручную. Создай его сам одной командой (один раз):

```bash
cd GreenhouseIoT
dotnet new sln -n GreenhouseIoT
dotnet sln add src/GreenhouseIoT.Domain/GreenhouseIoT.Domain.csproj
dotnet sln add src/GreenhouseIoT.Core/GreenhouseIoT.Core.csproj
dotnet sln add src/GreenhouseIoT.DeviceSimulator/GreenhouseIoT.DeviceSimulator.csproj
dotnet sln add src/GreenhouseIoT.App/GreenhouseIoT.App.csproj
dotnet sln add src/GreenhouseIoT.Tests/GreenhouseIoT.Tests.csproj
```

После этого просто открой папку `GreenhouseIoT` в Visual Studio (или
`GreenhouseIoT.sln` двойным кликом) — все 5 проектов появятся в
Solution Explorer.

**Важно:** `GreenhouseIoT.App` использует Windows Forms (`net8.0-windows`)
и соберётся только на Windows. `Domain`, `Core`, `DeviceSimulator` и
`Tests` — обычные `net8.0`, собираются и на Windows, и на Linux/macOS.

### Запуск прототипа (две программы одновременно)

1. Запусти **GreenhouseIoT.App** (F5 в Visual Studio, или
   `dotnet run --project src/GreenhouseIoT.App`) — поднимется окно
   дашборда и сервер на `127.0.0.1:5050`.
2. Запусти **GreenhouseIoT.DeviceSimulator** отдельно
   (`dotnet run --project src/GreenhouseIoT.DeviceSimulator`) — это
   «ESP32», который раз в секунду шлёт показания датчиков серверу.
3. В окне приложения начнут обновляться графики, таблица показаний и,
   при выходе значений за пороги, — исполнительные механизмы и
   оповещения.

### Запуск тестов

```bash
dotnet test src/GreenhouseIoT.Tests
```

## Архитектура и где искать требуемые элементы ООП

| Требование               | Где реализовано                                                                                                                                                |
| ------------------------ | -------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Инкапсуляция             | `SensorReading`, `ThresholdSetting` — приватный сеттер `Id`, валидация в конструкторах                                                                         |
| Наследование             | `SensorBase` → 4 датчика; `ActuatorBase` → 4 актуатора (`Core/Devices`)                                                                                        |
| Полиморфизм              | `IControlStrategy` — `BelowMinStrategy` / `AboveMaxStrategy` вызываются единообразно через интерфейс                                                           |
| Абстракция               | `ISensor`, `IActuator`, `IRepository<T>`, `IDataTransport`, `IControlStrategy`, `INotifier` (`Domain`)                                                         |
| Коллекции                | `List<T>`, `Dictionary<K,V>` (пороги/актуаторы), `Queue<T>` и `Stack<T>` (история оповещений, `AlertService`)                                                  |
| Исключения               | `SensorOutOfRangeException`, `DataTransportException`, `RepositoryException` + try/catch в `Transport.cs`, `MainForm.cs`                                       |
| GUI                      | Windows Forms, `GreenhouseIoT.App` (построен в коде, без .Designer.cs/.resx)                                                                                   |
| БД + CRUD                | `JsonFileRepository<T>` (работает из коробки) + готовый, но закомментированный `SqliteRepository<T>` на тот же интерфейс; CRUD-экран — `ThresholdSettingsForm` |
| Протокол передачи данных | `TcpServerTransport` / `TcpDeviceClient` — NDJSON поверх TCP-сокетов, архитектурно заменяемо на MQTT (см. ниже)                                                |
| Тестирование             | `GreenhouseIoT.Tests` (xUnit): DecisionEngine, репозиторий, доменные сущности                                                                                  |

## Если нужна «настоящая» СУБД вместо файлового JSON

В `Core/Repositories/Repositories.cs` внизу файла есть закомментированный
класс `SqliteRepository<T>`, реализующий тот же интерфейс `IRepository<T>`.
Чтобы включить:

1. Добавь пакет NuGet `Microsoft.Data.Sqlite` в `GreenhouseIoT.Core`.
2. Раскомментируй класс.
3. В `MainForm.cs` замени `new JsonFileRepository<...>(...)` на
   `new SqliteRepository<...>(...)`.

Остальной код не меняется — в этом смысл интерфейса `IRepository<T>`.

## Если нужен настоящий MQTT вместо TCP

Текущий протокол (`TcpServerTransport` / `TcpDeviceClient`) реализует
интерфейс `IDataTransport`. Для перехода на MQTT (пакет `MQTTnet`)
достаточно написать `MqttServerTransport`/`MqttDeviceClient` с тем же
интерфейсом — `MainForm` и `DeviceSimulator` не заметят разницы.

## Дальнейшее развитие (для максимальной оценки)

- Подключение реального ESP32 по Wi-Fi с датчиками DHT22 и датчиком
  влажности почвы вместо симулятора.
- Прогноз на основе ML (например, простая регрессия по истории NDVI/
  влажности) — задел уже есть в `DecisionEngine`.
- Мобильный клиент (просмотр показаний и оповещений).
- Шифрование TCP-канала (TLS) — вопрос безопасности IoT-устройств.
