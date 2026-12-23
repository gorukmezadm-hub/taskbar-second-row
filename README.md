# Second Row

**A second taskbar row for Windows 11 that shows every open window by name.** No grouping, no guessing which Excel file is which.

[Türkçe açıklama aşağıda](#türkçe)

![Buttons resize as windows open, and a colour line marks a notification](docs/demo.png)

![Close-up of the notification line](docs/closeup.png)

Windows 10 let you drag the taskbar to two rows. Windows 11 doesn't, and once the bar fills up it hides your windows behind one icon. Second Row adds its own row directly above the taskbar. It doesn't patch or inject anything into Windows, and it doesn't need administrator rights.

## What it does

- **One button per window, with its name.** Long names wrap to up to three lines, and the text shrinks to fit.
- **Modern look.** Rounded, softly lit buttons that match Windows 11.
- **Buttons size themselves.** They are wide when few windows are open and narrow as the row fills. When one row isn't enough, another appears.
- **Windows of the same program stay together.** Classic and new Outlook count as one program.
- **Notifications you can see.** A flowing colour line appears under a window that wants attention and goes away when you open it.
- **Shortcut box.** The orange button on the right opens your own list of files, folders, programs and scripts.
- **Reserves its own space**, so maximized windows don't cover it. Follows the Windows light or dark theme.

![30 windows on two rows](docs/crowded.png)

## Install

1. Download `SecondRow.zip` from [Releases](../../releases/latest) and unzip it to a folder you'll keep.
2. Run `SecondRow.exe`.
3. To start it with Windows, press `Win+R`, type `shell:startup`, and put a shortcut to `SecondRow.exe` in that folder.

The program isn't code-signed, so Windows SmartScreen may warn you the first time. If you'd rather not run a downloaded file, build it yourself. It takes one command and no SDK:

```
build.cmd
```

It works well with these settings under *Settings > Personalization > Taskbar > Taskbar behaviors*: always combine taskbar buttons, and the small taskbar size if your Windows version has it.

## Use

| Action | Result |
|---|---|
| Click a button | Bring the window to the front; click again to minimize it |
| Hover | Show the full name |
| Right-click a button | Close that window |
| Right-click the row | Open the shortcuts folder, or exit |
| Click ⚡ | Open the shortcut box |

**Adding shortcuts:** put shortcuts or files in the `Shortcuts` folder next to the program. To run a script without a console window, set the shortcut's *Comment* field to `hidden`. If the script copies something to the clipboard, Second Row tells you it's ready to paste.

## Good to know

- Tested on one PC: Windows 11 26H2 (build 26300), one screen at 100% scaling.
- It appears on the primary screen only.
- Some notification checks read English text from the Windows taskbar. On other display languages the colour line may miss some notifications or show extra ones.
- Programs with no open window have no button, so their notifications appear only on the Windows taskbar.

## Privacy

Second Row makes no network connections and writes no logs. It reads window titles, icons and taskbar badge text only to draw the row.

## Uninstall

Right-click the row, choose **Exit second row**, then delete the folder and the startup shortcut if you made one.

## Contributing

Bug reports are welcome, especially from other Windows versions, languages and multi-monitor setups. All the code is in [`SecondRow.cs`](SecondRow.cs). Names and comments in it are in Turkish.

Built with [Claude Code](https://claude.com/claude-code). MIT licensed.

---

## Türkçe

**Windows 11 için, açık her pencereyi adıyla gösteren ikinci görev çubuğu sırası.** Gruplama yok; hangi Excel dosyası hangisi diye aramazsınız.

Windows 10'da görev çubuğu iki sıra yapılabiliyordu, Windows 11'de yapılamıyor. Second Row, görev çubuğunun hemen üstüne kendi sırasını ekler. Windows'un dosyalarına dokunmaz, yönetici izni istemez.

- **Her pencereye adıyla ayrı düğme.** Uzun adlar üç satıra kadar yayılır, yazı sığacak kadar küçülür.
- **Modern görünüm.** Yuvarlak köşeli, hafif gölgeli düğmeler.
- **Kendiliğinden ayarlanan genişlik.** Az pencerede düğmeler geniş, çok pencerede dardır. Sığmazsa yeni sıra açılır.
- **Aynı programın pencereleri yan yana durur.**
- **Bildirim çizgisi.** Dikkat isteyen pencerenin altında renkli bir çizgi akar, pencereyi açınca söner.
- **Kısayol kutusu.** Sağdaki turuncu düğme kendi dosya, klasör, program ve betik listenizi açar.

**Kurulum:** [Releases](../../releases/latest) sayfasından `SecondRow.zip` dosyasını indirin, kalıcı bir klasöre açın ve `SecondRow.exe` dosyasını çalıştırın. Windows ile başlaması için `Win+R` > `shell:startup` klasörüne kısayolunu koyun. Program imzalı olmadığı için SmartScreen ilk açılışta uyarabilir. İsterseniz `build.cmd` ile kendiniz derleyebilirsiniz.

**Kısayol eklemek:** Kısayolları programın yanındaki `Shortcuts` klasörüne koyun. Bir betik siyah pencere açmadan çalışsın isterseniz kısayolun *Açıklama* alanına `gizli` yazın.

**Kapatmak:** Çubuğa sağ tıklayıp **İkinci çubuğu kapat** deyin.

**Sınırlar:** Tek bilgisayarda, Windows 11 26H2 ve tek ekranla denendi. Yalnız ana ekranda görünür. Bildirimlerin bir kısmı İngilizce Windows metinlerine bakar; Türkçe Windows'ta eksik veya fazla yanabilir. İnternete bağlanmaz, kayıt tutmaz.
