# African Hardware Monitor (AHM)

**Портативный монитор оборудования Windows в фирменной стилистике African Party.**

[⬇ Скачать последнюю версию](https://github.com/Heiz-LS/African-Hardware-Monitor/releases/latest)

## Возможности
- Температуры, частоты, мощность, загрузка CPU/GPU и обороты вентиляторов.
- Сведения о процессоре, материнской плате, BIOS и оперативной памяти.
- Живые графики, минимум и максимум, поиск и фильтрация показаний.
- Экспорт и запись CSV.
- Тёмный зелёно-золотой интерфейс African Party.

## Запуск
1. Скачайте `AHM-1.1.2-win-x64.zip` из Releases, распакуйте и запустите `AHM.exe`.
2. Требуется Windows 10/11 x64 и .NET Framework 4.7.2 или новее.
3. Для расширенных показаний CPU и платы установите [официальный PawnIO](https://pawnio.eu/) отдельно и запустите AHM от имени администратора.

Программа не изменяет настройки частот и вентиляторов, не отправляет мониторинг на сервер. Доступность датчиков зависит от оборудования. Сборка не подписана Authenticode; контрольная сумма SHA-256 и лицензии сторонних компонентов входят в релиз.

## Технологии
C#, Windows Forms, System.Drawing/GDI+, Windows API, LibreHardwareMonitorLib 0.9.6, NVIDIA SMI.

**English:** Portable Windows hardware monitor featuring live charts, CPU/GPU/motherboard telemetry and CSV export. Extract the release ZIP and run AHM.exe. Advanced sensors require the official PawnIO driver and administrator privileges.

## Сборка из исходного кода

[Инструкция по сборке](BUILD.md) · [Лицензии сторонних компонентов](THIRD-PARTY-NOTICES.txt).
