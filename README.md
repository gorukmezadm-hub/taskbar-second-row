# Second Row

**A second taskbar row for Windows 11 that shows every open window by name.** No grouping, no guessing which Excel file is which.

[Türkçe açıklama aşağıda](#türkçe)

![Buttons resize as windows open, and a colour line marks a notification](docs/demo.png)

![Close-up of the notification line](docs/closeup.png)

Windows 10 let you drag the taskbar to two rows. Windows 11 doesn't, and once the bar fills up it hides your windows behind one icon. Second Row adds its own row directly above the taskbar. It doesn't patch or inject anything into Windows, and it doesn't need administrator rights.

## What it does

- **One button per window, with its name.** Long names wrap, and the text shrinks to fit, down to a smallest size you choose. The program's name is left off the end, since the icon already shows it.
- **Modern look.** Rounded, softly lit buttons that match Windows 11.
- **Buttons size themselves.** They are wide when few windows are open and narrow as the row fills. When one row isn't enough, another appears.
- **Windows of the same program stay together.** Classic and new Outlook count as one program.
- **Grouped by screen.** With several screens, buttons follow the screens from left to right, with a thin dark red line between them. You can turn this off in settings.
- **Drag to move or close.** Drag a button to another screen's section to move the window there, or into the ✕ circle that appears above to close it.
- **Notifications you can see.** A flowing colour line appears under a window that wants attention and goes away when you open it.
- **Large live previews.** Rest on a button for 2 seconds to see the window, even a minimized one. After that, other previews open at once until you click.
- **Shortcut box.** The orange button on the right opens your own list of files, programs and scripts. Add one with **+**.
- **Settings.** Preview delay and size, light on/off and colour speed, button size and width, smallest text.
- **One-click update.** **Update** in the settings window installs the latest version and restarts the program.
- **Eight languages** and a built-in quick guide: Türkçe, English, Français, Español, Deutsch, Italiano, Português, Dansk.
- **Reserves its own space**, so maximized windows don't cover it. Follows the Windows light or dark theme.

![30 windows on two rows](docs/crowded.png)

![Settings window with the quick guide open](docs/settings.png)

## Install

1. Download `SecondRow.zip` from [Releases](../../releases/latest) and unzip it to a folder you'll keep.
2. Run `SecondRow.exe`.
3. To start it with Windows, press `Win+R`, type `shell:startup`, and put a shortcut to `SecondRow.exe` in that folder.

The program isn't code-signed, so Windows SmartScreen may warn you the first time. If you'd rather not run a downloaded file, build it yourself. It takes one command and no SDK:

```
build.cmd
```

It works well with these settings under *Settings > Personalization > Taskbar > Taskbar behaviors*: always combine taskbar buttons, and the small taskbar size if your Windows version has it.

## Update

Click the thin line at the far right, then **Update**. Second Row downloads the latest release from this page, checks its SHA-256 digest, replaces itself and restarts. Your settings and shortcuts stay. A virus scan can make this take up to about 15 seconds.

Versions before 1.2.2 don't have the button: download `SecondRow.zip` once and replace `SecondRow.exe` yourself.

## Use

| Action | Result |
|---|---|
| Click a button | Bring the window to the front; click again to minimize it |
| Hover | Show the full name; after 2 seconds, a large preview |
| Drag a button to another screen's section | Move the window to that screen |
| Drag a button into the ✕ circle | Close the window; drop it anywhere else to cancel |
| Right-click a button | Close that window |
| Right-click the row | Open the shortcuts folder or settings, or exit |
| Click ⚡ | Open the shortcut box |
| Click the thin line at the far right | Open settings; **?** there opens the quick guide |

A blue line marks the selected window. When none is selected, a light blue line marks the topmost visible one.

**Shortcuts:** click **+** in the box and pick a program or file. Right-click a shortcut to remove it (it goes to the Recycle Bin; the original file isn't touched). For `.bat` and `.cmd` files the same menu has **Run without a console window**. If such a script copies something to the clipboard, Second Row tells you it's ready to paste. The shortcuts live in the `Shortcuts` folder next to the program.

## Good to know

- Tested on one PC: Windows 11 26H2 (build 26300), with one screen at 100% scaling and with three screens, the main one at 125%.
- The row appears on the primary screen only, but lists the windows of all screens.
- The translations haven't been checked by native speakers. Corrections are welcome.
- Some notification checks read English text from the Windows taskbar. On other display languages the colour line may miss some notifications or show extra ones.
- Programs with no open window have no button, so their notifications appear only on the Windows taskbar.

## Privacy

Second Row connects to the internet only when you click **Update**, and then only to GitHub. It never checks by itself. It writes no logs. It reads window titles, icons and taskbar badge text only to draw the row. Previews are drawn live by Windows and never saved. Your settings are kept in `settings.ini` next to the program.

## Uninstall

Right-click the row, choose **Exit second row**, then delete the folder and the startup shortcut if you made one.

## Contributing

Bug reports are welcome, especially from other Windows versions, languages and multi-monitor setups. All the code is in [`SecondRow.cs`](SecondRow.cs). Names and comments in it are in Turkish.

Built with [Claude Code](https://claude.com/claude-code). MIT licensed.

---

## Türkçe

**Windows 11 için, açık her pencereyi adıyla gösteren ikinci görev çubuğu sırası.** Gruplama yok; hangi Excel dosyası hangisi diye aramazsınız.

Windows 10'da görev çubuğu iki sıra yapılabiliyordu, Windows 11'de yapılamıyor. Second Row, görev çubuğunun hemen üstüne kendi sırasını ekler. Windows'un dosyalarına dokunmaz, yönetici izni istemez.

- **Her pencereye adıyla ayrı düğme.** Uzun adlar alt satıra geçer, yazı sizin seçtiğiniz sınıra kadar küçülür. Sondaki program adı yazılmaz, simge zaten gösterir.
- **Modern görünüm.** Yuvarlak köşeli, hafif gölgeli düğmeler.
- **Kendiliğinden ayarlanan genişlik.** Az pencerede düğmeler geniş, çok pencerede dardır. Sığmazsa yeni sıra açılır.
- **Aynı programın pencereleri yan yana durur.**
- **Ekranlara göre ayırma.** Birden çok ekranda düğmeler ekranların sırasıyla soldan sağa dizilir, aralarında ince bordo bir çizgi durur. Ayarlardan kapatılabilir.
- **Sürükleyerek taşıma ve kapatma.** Düğmeyi başka ekranın bölümüne bırakınca pencere o ekrana geçer; yukarıda çıkan çarpılı yuvarlağa bırakınca kapanır.
- **Bildirim çizgisi.** Dikkat isteyen pencerenin altında renkli bir çizgi akar, pencereyi açınca söner.
- **Büyük canlı önizleme.** Bir düğmenin üstünde 2 saniye bekleyince pencere büyük görünür. Sonra, siz tıklayana kadar öbürleri beklemeden açılır.
- **Kısayol kutusu.** Sağdaki turuncu düğme kendi dosya, program ve betik listenizi açar.
- **Ayarlar.** En sağdaki ince çizgiye tıklayın: önizleme süresi ve boyutu, bildirim ışığı, düğme boyu, en küçük yazı ve sekiz dil. Oradaki **?** kısa kılavuzu açar.
- **Tek tıkla güncelleme.** Ayarlardaki **Güncelle** düğmesi son sürümü indirir, doğrular, kurar ve programı yeniden açar. 1.2.2'den eski sürümlerde düğme yoktur; bir kez elle indirin.

**Kurulum:** [Releases](../../releases/latest) sayfasından `SecondRow.zip` dosyasını indirin, kalıcı bir klasöre açın ve `SecondRow.exe` dosyasını çalıştırın. Windows ile başlaması için `Win+R` > `shell:startup` klasörüne kısayolunu koyun. Program imzalı olmadığı için SmartScreen ilk açılışta uyarabilir. İsterseniz `build.cmd` ile kendiniz derleyebilirsiniz.

**Kısayollar:** Kutudaki **+** ile program veya dosya seçin. Çıkarmak için kısayola sağ tıklayın; asıl dosya silinmez. `.bat` ve `.cmd` dosyalarında aynı menüde **Siyah pencere açmadan çalıştır** seçeneği vardır.

**Kapatmak:** Çubuğa sağ tıklayıp **İkinci çubuğu kapat** deyin.

**Sınırlar:** Tek bilgisayarda, Windows 11 26H2 ile, tek ekranda ve üç ekranda denendi. Çubuk yalnız ana ekranda görünür, ama bütün ekranlardaki pencereleri gösterir. Bildirimlerin bir kısmı İngilizce Windows metinlerine bakar; Türkçe Windows'ta eksik veya fazla yanabilir. İnternete yalnız siz **Güncelle** düğmesine basınca ve yalnız GitHub'a bağlanır. Kayıt tutmaz.
