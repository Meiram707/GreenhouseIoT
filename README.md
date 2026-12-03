# GreenhouseIoT

Прототип интеллектуальной IoT-системы управления теплицей: датчики →
контроллер → протокол передачи данных → сервер с базой данных →
визуализация → интеллектуальный анализ.

Проект выполнен в рамках курса «Проектирование интеллектуальных систем
промышленной автоматизации» (СРС4), тема №3 — IoT-система
интеллектуального управления теплицей.

Физического ESP32 и датчиков в проекте нет — аппаратная часть честно
симулируется программно. Архитектура при этом спроектирована так, будто
на другом конце провода работает настоящий контроллер: переход на
реальное железо сводится к замене одного класса (`TcpDeviceClient`),
а не к переписыванию системы.

## Возможности

- Сбор данных с четырёх виртуальных датчиков (температура, влажность
  воздуха, влажность почвы, освещённость) в реальном времени
- Передача данных между устройством и сервером по сети (TCP + JSON)
- Автоматическое управление исполнительными механизмами по пороговым
  правилам (вентилятор, насос полива, обогреватель, фитолампа)
- Оповещения при выходе показаний за допустимый диапазон
- Визуализация: живые графики, журнал показаний, панель состояния
- CRUD-интерфейс для редактирования пороговых правил
- Юнит-тесты на ключевую бизнес-логику (xUnit)

## Структура решения

```
GreenhouseIoT/
├── src/
│   ├── GreenhouseIoT.Domain/          сущности, интерфейсы, абстрактные классы, исключения
│   ├── GreenhouseIoT.Core/            датчики/актуаторы, стратегии, DecisionEngine,
│   │                                   репозитории (JSON + опционально SQLite), TCP-протокол
│   ├── GreenhouseIoT.DeviceSimulator/ консольное приложение в роли ESP32
│   ├── GreenhouseIoT.App/             WinForms: дашборд, сервер, CRUD порогов
│   └── GreenhouseIoT.Tests/           юнит-тесты (xUnit)
├── docs/
│   └── uml-class-diagram.png          диаграмма классов
└── README.md
```

## Требования

- .NET 8 SDK
- Windows — для сборки и запуска `GreenhouseIoT.App` (Windows Forms)
- `GreenhouseIoT.Domain`, `.Core`, `.DeviceSimulator` и `.Tests` —
  обычные библиотеки `net8.0`, собираются на Windows, Linux и macOS

## Сборка

Решение сознательно поставляется без `.sln`-файла. Сгенерировать его
можно одной командой из корня репозитория:

```bash
dotnet new sln -n GreenhouseIoT
dotnet sln add src/GreenhouseIoT.Domain/GreenhouseIoT.Domain.csproj
dotnet sln add src/GreenhouseIoT.Core/GreenhouseIoT.Core.csproj
dotnet sln add src/GreenhouseIoT.DeviceSimulator/GreenhouseIoT.DeviceSimulator.csproj
dotnet sln add src/GreenhouseIoT.App/GreenhouseIoT.App.csproj
dotnet sln add src/GreenhouseIoT.Tests/GreenhouseIoT.Tests.csproj
```

После этого решение можно открыть в Visual Studio (`GreenhouseIoT.sln`)
— все пять проектов появятся в Solution Explorer.

## Запуск

Прототип состоит из двух независимых процессов, которые запускаются
одновременно:

```bash
# 1. Сервер и дашборд — поднимает TCP-сервер на 127.0.0.1:5050
dotnet run --project src/GreenhouseIoT.App

# 2. Симулятор устройства — раз в секунду отправляет показания на сервер
dotnet run --project src/GreenhouseIoT.DeviceSimulator
```

После подключения устройства на дашборде появляются живые графики,
журнал показаний и, при выходе значений за пороги, — реакция
исполнительных механизмов и оповещения.

## Тестирование

```bash
dotnet test src/GreenhouseIoT.Tests
```

## Архитектура и принципы ООП

| Принцип / требование     | Реализация                                                                                                                            |
| ------------------------ | ------------------------------------------------------------------------------------------------------------------------------------- |
| Инкапсуляция             | `SensorReading`, `ThresholdSetting` — приватный сеттер `Id`, валидация в конструкторах                                                |
| Наследование             | `SensorBase` → 4 датчика; `ActuatorBase` → 4 актуатора (`Core/Devices`)                                                               |
| Полиморфизм              | `IControlStrategy`: `BelowMinStrategy` и `AboveMaxStrategy` вызываются единообразно через интерфейс                                   |
| Абстракция               | `ISensor`, `IActuator`, `IRepository<T>`, `IDataTransport`, `IControlStrategy`, `INotifier` (`Domain`)                                |
| Коллекции                | `List<T>`, `Dictionary<K,V>`, `Queue<T>` и `Stack<T>` (история оповещений в `AlertService`)                                           |
| Исключения               | `SensorOutOfRangeException`, `DataTransportException`, `RepositoryException` + обработка в `Transport.cs`, `MainForm.cs`              |
| GUI                      | Windows Forms (`GreenhouseIoT.App`), построен в коде                                                                                  |
| БД и CRUD                | `JsonFileRepository<T>` «из коробки» + альтернативная реализация на SQLite на том же интерфейсе; CRUD-экран — `ThresholdSettingsForm` |
| Протокол передачи данных | `TcpServerTransport` / `TcpDeviceClient` — NDJSON поверх TCP, архитектурно заменяемо на MQTT                                          |
| Тестирование             | `GreenhouseIoT.Tests` (xUnit): движок решений, репозиторий, доменные сущности                                                         |

## Расширение

**SQLite вместо файлового JSON-хранилища.** В
`Core/Repositories/Repositories.cs` есть готовая реализация
`SqliteRepository<T>` на том же интерфейсе `IRepository<T>`. Для
активации достаточно подключить пакет NuGet `Microsoft.Data.Sqlite` и
заменить создание репозитория в `MainForm.cs` — остальной код не
меняется.

**MQTT вместо TCP.** Протокол передачи данных скрыт за интерфейсом
`IDataTransport`. Реализация `MqttServerTransport` / `MqttDeviceClient`
(например, на базе `MQTTnet`) подключается без изменений в `MainForm`
и `DeviceSimulator`.

## Дальнейшее развитие

- Подключение реального ESP32 по Wi-Fi с датчиками DHT22 и датчиком
  влажности почвы вместо симулятора
- Прогноз на основе ML по истории показаний
- Мобильный клиент для просмотра показаний и оповещений
- TLS-шифрование канала передачи данных

## Автор

Ержанов Мейрам, Kazakh Agrotechnical University им. С. Сейфуллина
