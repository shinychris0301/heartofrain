# Золотое сердце 0.9.219 для RuStore

Пакет обновляет существующее приложение `com.heartoftherain.game`. Код версии — `408`. Подготовлены русские примечания к выпуску и контрольная сумма. [Материалы для RuStore](Upload/0.9.219-408)

Размер подписанного APK — 292 274 176 байт. SHA-256 — `067e0f4b91245330591230c0cf0e1b1e9d23b885408de50ad9354c86a0de2a98`. Сборка прошла без ошибок и предупреждений Unity. [Подписанный APK](Upload/0.9.219-408/GoldenHeart_0.9.219_408.apk) · [Контрольная сумма](Upload/0.9.219-408/SHA256.txt) · [Квитанция сборки](../../Verification/Campaign/Release408/Build.json) · [Отчёт проверки](../../Verification/Campaign/Release408/README.md)

В комплект входят три русскоязычных снимка Android из сборки 408. На одном экземпляре LDPlayer проверены 19 экранов и 13 игровых входов. [Снимки для карточки](Upload/0.9.219-408/PhoneScreenshots) · [Результаты игровых проверок](../../Verification/Campaign/Release408/Campaign/DeviceRegression.json)

На Android восстановили изображения целей и препятствий пятой главы. В предыдущей сборке перед уровнем 201 счётчик правильно показывал 20 речных рыб, но вместо значка отображался белый квадрат. В проект Android теперь включаются все двадцать изображений пятой главы с их настройками импорта. [Экран с дефектом](../../Verification/Campaign/Release407/Campaign/L201-Preview.webp) · [Список добавленных ресурсов](../../Verification/Campaign/Release408/ChangedStagedInputs.json)

Обновление также включает исправления Дозорного фонаря и пустой плашки задания на главном экране. Владелец одобрил бронзовую рамку поля для публикации 4 декабря 2026 года. [Сравнение рамок](../../Verification/Campaign/Release407/BoardBorderComparison.webp) · [Проверка фонаря на Android](../../Verification/Campaign/Release407/Features/LanternMotionComparison.json)

При проверке сборочной машины и Android служебные страницы, политика конфиденциальности, условия и поддержка на `api.novamind-it.ru` не ответили на HTTPS-запросы. Повторная проверка от 4 декабря дала тот же результат, а контрольный запрос к RuStore получил HTTP 200. [Повторная проверка](../../Verification/Campaign/Release408/ApprovedReleaseRecheck.json) · [Результаты контрольных запросов на Android](../../Verification/Campaign/Release407/Features/DeviceNetwork.json)
