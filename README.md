<div align="center">

<img src="assets/icon.png" width="96" alt="MinimizeToTray">

# MinimizeToTray

**Згортай будь-яке вікно Windows у трей однією комбінацією клавіш.**

[![Release](https://img.shields.io/github/v/release/kakagawa/MinimizeToTray?label=%D0%B7%D0%B0%D0%B2%D0%B0%D0%BD%D1%82%D0%B0%D0%B6%D0%B8%D1%82%D0%B8&color=2563eb)](https://github.com/kakagawa/MinimizeToTray/releases/latest)
[![Build](https://img.shields.io/github/actions/workflow/status/kakagawa/MinimizeToTray/build.yml?branch=main)](https://github.com/kakagawa/MinimizeToTray/actions/workflows/build.yml)
![Windows](https://img.shields.io/badge/Windows-7%E2%80%9311-0078D6?logo=windows)
[![License: MIT](https://img.shields.io/badge/license-MIT-f97316)](LICENSE)

</div>

---

## Можливості

- **Будь-яке вікно в трей.** Активне вікно зникає з екрана й панелі задач, а в треї з'являється його власна іконка.
- **Повернення одним кліком.** Клік по іконці в треї повертає вікно на місце, у тому ж розмірі й стані.
- **Свої гарячі клавіші.** На кожну дію можна призначити скільки завгодно комбінацій із Ctrl, Alt, Shift і Win.
- **Автозапуск** разом з Windows, вмикається галочкою в налаштуваннях.
- **Українська та англійська.** За замовчуванням береться мова Windows, змінити можна в налаштуваннях.
- **Нічого не губиться.** При виході з програми всі сховані вікна повертаються.
- **Легка.** Один exe на ~25 КБ, працює на .NET Framework 4, який уже є у Windows. Нічого доставляти не треба.

## Встановлення

Завантаж останню версію зі сторінки **[Releases](https://github.com/kakagawa/MinimizeToTray/releases/latest)**:

| Файл | Що це |
| --- | --- |
| `MinimizeToTray-Setup-x.y.z.exe` | Інсталятор. Права адміністратора не потрібні, є ярлик у меню «Пуск», автозапуск і нормальне видалення через «Програми та компоненти». |
| `MinimizeToTray-portable-x.y.z.zip` | Портативна версія: розпакуй у будь-яку папку й запусти. |

> Windows SmartScreen може попередити про невідомого видавця, бо exe не підписаний. Натисни «Докладніше» → «Виконати все одно».

## Гарячі клавіші за замовчуванням

| Комбінація | Дія |
| --- | --- |
| <kbd>Alt</kbd> + <kbd>F1</kbd> | Згорнути активне вікно в трей |
| <kbd>Alt</kbd> + <kbd>F2</kbd> | Розгорнути останнє згорнуте вікно |
| <kbd>F10</kbd> | Розгорнути всі згорнуті вікна |

**Налаштування** відкриваються подвійним кліком по іконці програми в треї або через її меню → «Налаштування...». Там можна:

- призначити свої комбінації на кожну дію: «Додати...» і натиснути потрібні клавіші;
- змінити мову інтерфейсу;
- увімкнути запуск разом з Windows.

Через меню цієї ж іконки (права кнопка) можна повернути будь-яке сховане вікно зі списку.

Налаштування зберігаються в `MinimizeToTray.ini` поруч з exe. Його можна редагувати й вручну:

```ini
language=uk
hide=Alt+F1, Ctrl+Shift+H
restore=Alt+F2
restoreall=F10
```

Назви клавіш беруться з [`System.Windows.Forms.Keys`](https://learn.microsoft.com/dotnet/api/system.windows.forms.keys): `F1`, `A`, `D1` (цифра 1), `NumPad0`, `Pause`, `Oemtilde` тощо.

## Що варто знати

- **Глобальні гарячі клавіші перехоплюються в усіх програмах.** Наприклад, <kbd>F10</kbd> перестане відкривати меню чи робити крок у дебагері. Якщо це заважає, признач іншу комбінацію.
- **Вікна, запущені від адміністратора**, Windows не дає ховати звичайній програмі. Щоб працювало й з ними, запусти MinimizeToTray від адміністратора.
- **Якщо процес вбити примусово** (через диспетчер задач), сховані вікна лишаться невидимими, поки не перезапустиш їхні програми. Закривай через меню в треї → «Вихід».

## Збірка з вихідного коду

Потрібна лише Windows: компілятор C# входить до .NET Framework.

```bat
build.bat
```

Інсталятор збирається через [Inno Setup 6](https://jrsoftware.org/isinfo.php):

```bat
"%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" installer.iss
```

Реліз публікується автоматично: онови версію в `AssemblyVersion` / `AssemblyFileVersion` у `MinimizeToTray.cs` і запуш тег `vX.Y.Z`. GitHub Actions збере exe, інсталятор і zip, протестує встановлення й видалення та створить реліз.

## Ліцензія

[MIT](LICENSE)
