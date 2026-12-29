# Custom Cursor Animal Windows (Cat Cursor Free)

Kursor hewan peliharaan animasi 3D prosedural untuk Windows 10/11 — dibangun 100% dari C# + GDI+ tanpa aset eksternal maupun dependensi NuGet. Mendukung **43 pilihan hewan** dalam **11 arketipe gerak & topologi 3D**, suara ElevenLabs offline per spesies, serta mode **Full Overlay (`uiAccess`)** agar tetap tampil di atas Start Menu, Search, menu klik kanan modern Windows 11, dan Task Manager.

![Lineup 43 hewan](docs/zoo-all.png)

---

## Fitur Utama

- **43 Hewan / Bulu dalam 11 Arketipe Rig 3D** (`Cat`, `Dog`, `Rabbit`, `Hamster`, `Bear`, `Giraffe`, `Bird`, `Flyer`, `Frog`, `Swimmer`, `Jelly`):
  - **Cats (6):** Black cat (default), Orange tabby, White silver tabby, Gray tabby, Cream tabby, Chocolate tabby
  - **Small & Cute (6):** Brown puppy (`dog`), Gray rabbit (`rabbit`), Golden hamster (`hamster`), Hedgehog (`hedgehog`), Field mouse (`mouse`), Squirrel (`squirrel`)
  - **Wild & Bears (9):** Red fox (`fox`), Brown bear (`bear`), Giant panda (`panda`), Koala (`koala`), Tiger (`tiger`), Lion (`lion`), Monkey (`monkey`), Raccoon (`raccoon`), Red panda (`redpanda`)
  - **Farm & Safari (8):** Piglet (`pig`), Dairy cow (`cow`), Sheep (`sheep`), Fawn deer (`deer`), Giraffe (`giraffe`), Zebra (`zebra`), Elephant (`elephant`), Capybara (`capybara`)
  - **Birds (7):** Penguin (`penguin`), Duckling (`duck`), Chicken (`chicken`), Owl (`owl` — terbang), Bald eagle (`eagle` — terbang), Garuda (`garuda` — terbang), Pigeon (`pigeon` — terbang)
  - **Aquatic & Amphibians (7):** Arowana (`arowana` — renang lateral & sisik emas), Shark (`shark` — renang torpedo & sirip dorsal), Whale (`whale` — ekor horizontal naik-turun & semprotan air), Jellyfish (`jellyfish` — lonceng berdenyut & tentakel melambai), Axolotl (`axolotl`), Tree frog (`frog`), Turtle (`turtle`)
- **Rig 3D Prosedural & 16 Klip Animasi:** pose hidup di ruang 3D lantai (proyeksi kamera elevasi 22°), 4 kaki IK dua-tulang, ekor rantai 12 segmen, sirip & tentakel 3D khusus akuatik, kuping & aksesori per spesies, serta transisi *pose blending* mulus (`idle`, `walk`, `run`, `sit`, `loading`, `lieDown`, `sleep`, `wake`, `pawLeft/Right/Both`, `spinFall`, `purr360`, `stretch`, `meow`, `roll`).
- **Lokomosi Spesies Asli:** kelinci & katak melompat (*saltatorial*), hamster berlari cepat (*waddle scurry*), kura-kura berjalan lambat & tenang (*style-aware gait scale*), burung berjalan (`penguin`, `duck`, `chicken`) mengepakkan sayap sambil berjalan, burung terbang (`owl`, `eagle`, `garuda`, `pigeon`) bertengger saat diam lalu **terbang mengepakkan sayap lebar**, ikan (`arowana`, `shark`) berenang meliuk **lateral** kiri-kanan, paus (`whale`) mengayunkan ekor horizontal **naik-turun**, dan ubur-ubur (`jellyfish`) melayang dengan **lonceng berdenyut**.
- **Arah Gerak Sesuai Hewan:** ikan, hiu, dan paus menukik/menanjak mengikuti arah kursor; ubur-ubur berenang dengan lonceng di depan dan tentakel di belakang; burung tampil tiga-perempat saat terbang menyamping; hewan darat menengok ke arah kamera saat jalan menyamping.
- **Detail & Karakter per Hewan:** shading dua nada, corak yang menempel di permukaan badan 3D, mulut/paruh yang terbuka saat bersuara, kumis, bulu, dan jari; plus lirikan, kedipan, kibasan kuping acak, serta gaya jalan khas tiap spesies.
- **50 Efek Suara ElevenLabs Tertanam (offline, + fallback sintetis):** 38 suara karakter unik (kucing + seluruh 37 hewan lainnya termasuk arowana, shark, whale, jellyfish) serta 12 suara interaksi bersama (tap paw kiri/kanan/tengah, scroll, pusing, mulai tidur, napas tidur (kucing mendengkur, hewan kecil dan hewan besar bernapas sendiri-sendiri), purr, pant anjing, dan gelembung air akuatik) dikompresi ke `sfx/sfxpack.bin` tanpa butuh internet maupun API key saat dijalankan.
- **7 Pilihan Click Marker:** `Paw`, `Dot`, `Star`, `Heart`, `Arrow`, `Cross`, dan `None`.
- **Batas Suara Tidur 3 Detik:** saat kursor diam dan hewan masuk mode tidur, suara tidur hanya berbunyi maksimal **3 detik** lalu berhenti otomatis (dan suara duduk `sit` hanya sekali per sesi), jadi tidak mengganggu saat menonton.
- **Mode Tenang:** hewan otomatis sembunyi dan diam saat ada game, video, atau presentasi fullscreen di depan, lalu muncul lagi begitu selesai. Bisa dimatikan.
- **Volume Terpisah:** klik & scroll, suara hewan, dan suara tidur punya slider sendiri di bawah volume utama.
- **Favorit & Ganti Otomatis:** beri bintang ke hewan kesukaan, lalu hewan berganti tiap hari atau tiap beberapa menit. Kalau belum ada favorit, dipilih dari semua hewan.
- **Aksesori:** topi, syal, kacamata, atau **Seasonal** yang berganti sendiri mengikuti bulan (topi Santa di Desember, bando merah putih di Agustus, topi penyihir di Oktober, dan lainnya).
- **Pengingat Istirahat / Pomodoro:** hewan mengingatkan lewat balon teks, tiap 15–120 menit atau pola Pomodoro 25/5 (istirahat panjang 15 menit tiap sesi keempat). Kalau komputer ditinggal 5 menit, itu dihitung istirahat.
- **Mood:** jam 22.00–05.00 hewan mengantuk, sering menguap, dan lebih cepat tidur; saat baterai 20% ke bawah tanpa charger, hewan lemas dan jalan lebih pelan.
- **Sembunyi dari Screenshot / Screen Share:** mendukung `WDA_EXCLUDEFROMCAPTURE` (Windows 10 2004+).

---

## Cara Install & Menjalankan

Tersedia dua pilihan di folder [`dist/`](dist):

### 1. Full Overlay (`CatCursorFree-Setup.exe`) — Direkomendasikan
Mode ini memasang aplikasi ke `C:\Program Files\CatCursorFree\` dengan manifest `uiAccess="true"` dan sertifikat code-signing lokal sehingga hewan tetap tampil penuh di atas **Start Menu**, **Search**, **Quick Settings**, **menu klik kanan modern Windows 11**, dan **jendela Admin**.

1. Unduh dan jalankan [`dist/CatCursorFree-Setup.exe`](dist/CatCursorFree-Setup.exe).
2. Jika muncul **Windows SmartScreen**, klik **More info → Run anyway**, lalu klik **Yes** pada prompt UAC.
3. Centang opsi **Jalankan otomatis saat Windows nyala (Startup)** jika ingin otomatis aktif setiap menyalakan laptop (opsional: **Buat shortcut di Desktop**).
4. Klik **Install & Run**.

**Uninstall bersih:** buka **Settings → Apps → Installed apps → Cat Cursor Free → Uninstall**, atau lewat Start Menu → **Cat Cursor Free → Uninstall Cat Cursor Free** (`CatCursorFree-Setup.exe --uninstall`). Semua proses, shortcut, registry, folder instalasi, dan sertifikat lokal akan dihapus bersih.

### 2. Mode Portable (`CatCursorFree.exe`)
Jika tidak ingin install atau tidak memakai akses Admin:
- Jalankan langsung [`dist/CatCursorFree.exe`](dist/CatCursorFree.exe) (butuh .NET Framework 4.x bawaan Windows 10/11).
- Di atas permukaan sistem berhak tinggi (Start Menu / Search), kursor otomatis beralih ke **mini pet cursor** sementara agar tetap responsif.

> **Catatan:** Jangan jalankan `dist/CatCursorFree-UIAccess.exe` secara langsung di luar `Program Files` karena Windows hanya mengizinkan biner `uiAccess="true"` berjalan dari lokasi tepercaya yang sudah ditandatangani.

---

## Cara Setting & Kontrol

### Lewat Ikon System Tray
Klik kanan ikon hewan di **system tray** (pojok kanan bawah taskbar, di sebelah jam) untuk mengakses menu cepat, atau **klik dua kali** untuk langsung membuka jendela Settings.

![Menu System Tray](docs/tray-menu.png)

| Menu | Fungsi |
|---|---|
| **Pause pet (Ctrl+Alt+C)** | Menjeda animasi sementara dan mengembalikan kursor panah normal Windows. Tekan `Ctrl+Alt+C` lagi untuk mengaktifkan kembali. |
| **Choose Animal Settings...** / **Settings...** | Membuka jendela pengaturan lengkap dengan live preview interaktif. |
| **Pet / Coat** | Ganti cepat salah satu dari 43 hewan (dikelompokkan dalam 6 kategori). |
| **Favorites** | Pilih hewan favorit, beri/cabut bintang hewan aktif, atur ganti otomatis (manual / harian / tiap beberapa menit), atau **Next pet now**. |
| **Accessory** | Pilih aksesori: tanpa aksesori, topi, syal, kacamata, atau mengikuti musim. |
| **Size / Pointer / Click marker** | Atur ukuran cepat (85% / 115% / 150%), mode ganti kursor vs ikut di samping panah, dan marker klik (`Paw` / `Dot` / `None`). |
| **Sticker outline (white rim)** | Nyalakan/matikan garis tepi putih bergaya stiker. |
| **Sounds & Sound volume** | Nyalakan/matikan efek suara serta atur volume (30% / 60% / 80% / 100%). |
| **Break reminder** | Mati, berkala, atau Pomodoro; menampilkan sisa waktu dan **Restart timer**. |
| **Hide in fullscreen apps** | Nyalakan/matikan mode tenang. |
| **Start with Windows** | Aktifkan/nonaktifkan auto-start saat login Windows. |
| **Exit** | Menutup aplikasi sepenuhnya dan memulihkan kursor normal Windows. |

### Lewat Jendela Settings Modern
![UI Settings](docs/settings-ui.png)

1. **Live Preview Card (bagian atas):** menampilkan hewan aktif secara *real-time* 60 fps. Kamu bisa langsung mengarahkan kursor, klik, drag, atau scroll di dalam kotak preview; jarak panah kursor juga otomatis bergeser mengikuti slider **Pointer gap**.
2. **Animal Picker (Grid 8 kolom):** klik salah satu ikon bulat untuk mengganti hewan secara instan (cincin emas menandakan pilihan aktif). **Klik kanan** ikon untuk memberi atau mencabut bintang favorit.
   - **Change pet (`Manual` | `Daily` | `Every 30 min`):** ganti hewan otomatis dari daftar favorit.
   - **Accessory:** pilih aksesori yang dipakai hewan.
3. **Slider Pengaturan:**
   - **Size (`50–250 px`):** mengatur skala ukuran hewan di layar.
   - **Pointer gap (`0–32 px`):** mengatur jarak antara ujung panah/hotspot dan posisi hewan.
   - **Max follow speed (`10–100%`):** mengatur kecepatan hewan mengejar gerakan mouse.
   - **Overall volume (`0–100%`):** volume utama untuk semua suara.
   - **Clicks and scroll / Animal voice / Sleeping (`0–100%`):** volume tiap jenis suara; contoh suaranya diputar saat slider dilepas.
   - **Break reminder** & **Remind me every (`15–120 menit`):** mode dan jarak pengingat istirahat.
4. **Toggle Switch (scroll ke bawah di panel Settings):**
   - **Sleep when idle:** jika aktif, hewan akan duduk lalu tertidur (`Zzz`) saat mouse diam lama.
   - **Moods:** reaksi mengantuk di malam hari dan lemas saat baterai rendah.
   - **Hide and mute in fullscreen apps:** mode tenang saat ada aplikasi fullscreen.
   - **Replace cursor:** menggantikan panah sistem dengan hewan (`ON`), atau membiarkan panah tampil di samping hewan (`OFF`).
   - **Sticker outline:** menyalakan/mematikan rim putih di sekeliling hewan.
   - **Sounds:** mengaktifkan/mematikan seluruh efek suara sintetis.
   - **Start with Windows:** menjalankan aplikasi otomatis saat laptop dinyalakan.
5. **Click marker (`Paw` | `Dot` | `Star` | `Heart` | `Arrow` | `Cross` | `None`):** memilih penanda visual saat melakukan klik.
6. **Reset defaults / Cancel / Save:** kembalikan ke setelan awal, batalkan perubahan, atau simpan permanen ke `%APPDATA%\CatCursorFree\config.ini`.

![Grid avatar 32 hewan utama](docs/zoo-badges.png)

### Interaksi Mouse & Shortcut
- **Gerak mouse:** hewan menoleh dan berlari/melompat mengejar pointer.
- **Klik kiri / kanan / tengah:** hewan memukul dengan paw + suara tap & reaksi berbeda.
- **Tahan klik:** hewan ikut tergendong/di-drag.
- **Scroll wheel:** hewan berguling / berputar.
- **Goyang mouse cepat:** hewan pusing dengan bintang berputar di sekitar kepala.
- **Tombol Volume Windows (`Vol+` / `Vol-` / `Mute`):** memicu gelembung panggilan khas hewan (`MEOW!`, `WOOF!`, `THUMP!`, `SQUEAK!`, dll.) tanpa mengganggu fungsi volume sistem.
- **`Ctrl+Alt+C`:** shortcut global pause/resume kapan saja.

---

## Pemulihan Darurat Jika Kursor Hilang

Jika aplikasi dimatikan paksa (misalnya lewat *End Task*) dan panah kursor belum kembali normal:

```powershell
dist\CatCursorFree.exe --restore-cursors
```

Atau tekan **`Ctrl+Alt+C`** saat aplikasi masih berjalan.

---

## Build dari Source

Membutuhkan Windows dengan **.NET Framework 4.x** (compiler `csc.exe` bawaan Windows di `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`):

```cmd
build.cmd
```

Script `build.cmd` menghasilkan 3 biner di folder `dist\`:
- `dist\CatCursorFree.exe` — build portable & CLI
- `dist\CatCursorFree-UIAccess.exe` — build `uiAccess="true"`
- `dist\CatCursorFree-Setup.exe` — installer/uninstaller GUI standalone

### Argumen CLI untuk Pengujian & Render
| Argumen | Fungsi |
|---|---|
| `--selftest <file.png> [coat]` | Render grid 6×4 seluruh 16 klip + pose sudut |
| `--motion <file.png> [coat]` | Render 10 frame transisi sesi penuh |
| `--directions <file.png> <coat,coat,...>` | Render tiap hewan bergerak ke 8 arah lewat engine asli |
| `--closeup <file.png> <coat,coat,...>` | Render besar per hewan (depan, 3/4, samping, belakang, bersuara, tidur) |
| `--sound-timeline <file.txt>` | Simulasi urutan suara semua hewan; exit 1 kalau ada yang tumpang tindih |
| `--companion-test <file.txt>` | Uji config, pengingat istirahat, rotasi hewan, mood, dan aksesori; exit 1 kalau ada yang gagal |
| `--moods <file.png> <coat,coat,...>` | Render mood (biasa, mengantuk, lemas) dan balon pengingat |
| `--wear <none\|hat\|scarf\|glasses\|season>` | Tambahan untuk perintah render: pakaikan aksesori |
| `--sweep <file.png> [coat]` | Uji stres 348 frame untuk cek clipping kanvas (`<file.png>.txt`) |
| `--showcase <file.png> [coat]` | Render grid 4×4 pose utama per spesies |
| `--zoo <file.png>` | Render lineup semua hewan |
| `--badges <file.png>` | Render seluruh avatar bulat dalam grid 8 kolom |
| `--preview-ui <file.png> [scroll]` | Render UI Settings ke PNG secara offscreen, opsional digulir sekian piksel |
| `--make-icon <file.ico> [coat]` | Buat ikon multi-resolusi (16, 32, 48, 256 px) |
| `--restore-cursors` | Pulihkan skema kursor standar Windows |
| `--quit` | Tutup instance aplikasi yang sedang berjalan dengan rapi |

---

## Struktur Proyek

| File | Deskripsi |
|---|---|
| `Config.cs` | Definisi 43 hewan, 11 arketipe `Species`, `Pose` 3D, serta baca/tulis `%APPDATA%\CatCursorFree\config.ini`. |
| `Clips.cs`, `SmallPetClips.cs`, `ZooClips.cs`, `AquaticClips.cs` | 16 klip animasi dan logika gait/blend untuk kucing, anjing, rabbit, hamster, bear, giraffe, bird, flyer, frog, swimmer, dan jelly. |
| `CatEngine.cs` | Controller fisika lantai, steering pointer/tail, *style-aware gait scale*, state machine tidur/pusing/drag/paw, dan transisi antar-klip. |
| `Renderer.cs`, `ZooRenderer.cs`, `AquaticRenderer.cs`, `Details.cs`, `RendererFx.cs` | Rig 3D prosedural (ellipsoid kepala, kapsul torso/leher, IK 4 kaki, sirip/tentakel akuatik, ekor dunia), aksesori spesies, efek FX, dan avatar ikon. |
| `Sound.cs`, `sfx/sfxpack.bin` | Pemutar 50 efek suara ElevenLabs tertanam (GZip delta-PCM, fallback sintetis otomatis) + antrean suara tidur (panggilan, rebahan, napas tidak pernah tumpang tindih) & suara air akuatik. |
| `tools/SfxPacker.cs`, `tools/GenerateSfx.ps1` | Utilitas offline untuk decode/trim/normalisasi/pack audio SFX ke `sfx/sfxpack.bin`. |
| `Accessories.cs` | Topi, syal, kacamata, aksesori musiman, dan balon pengingat. |
| `Companion.cs` | Timer istirahat/Pomodoro, rotasi hewan favorit, dan aturan mood. |
| `OverlayForm.cs`, `Native.cs` | Window layered click-through (`UpdateLayeredWindow`), deteksi oklusi band/UIPI, dan `CursorHider` (hidden & mini pet cursor). |
| `SettingsForm.cs` | UI Settings modern dengan live preview card, grid 8 kolom, slider & toggle custom. |
| `App.cs`, `Program.cs` | Tray menu, low-level mouse/keyboard hook, loop render 15 ms, dan entry point CLI. |
| `Setup.cs` | Installer/uninstaller GUI + generator sertifikat Code Signing lokal. |
| `build.cmd`, `uiaccess.manifest`, `setup.manifest`, `cat.ico` | Skrip build dan manifest/ikon aplikasi. |

---

## Lokasi File Konfigurasi

`%APPDATA%\CatCursorFree\config.ini`

```ini
Coat=black
SizePercent=115
PointerGap=8
FollowSpeedPercent=64
SleepWhenIdle=True
Marker=paw
MarkerColor=#FFC83D
Outline=True
Sticker=True
ReplaceCursor=True
Sounds=True
SoundVolume=80
HideFromCapture=True
SleepMs=3200
ClickVolume=100
VoiceVolume=100
SleepVolume=100
QuietFullscreen=True
Moods=True
Accessory=none
Favorites=
RotateMode=off
RotateMinutes=30
RotatedOn=
BreakMode=off
BreakMinutes=45
```
