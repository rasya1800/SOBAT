# 🌟 SOBAT AQUAPROOF (ACUM_Sobat_project_git)

Aplikasi **SOBAT Aquaproof** adalah platform loyalti dan reward pelanggan dari **PT Inter Aneka Lestari Kimia (ACUM)**.  
Dibangun menggunakan **Flutter** (frontend) dan **.NET Core API** (backend), aplikasi ini memungkinkan pengguna untuk:

- Login & registrasi pengguna baru.  
- Upload bukti pembelian produk Aquaproof.  
- Mengumpulkan & menukar poin dengan hadiah.  
- Melihat katalog produk dan promo aktif.  
- Mengelola profil, voucher, dan riwayat poin.  

---

## 🧱 Struktur Proyek

```
📦 Project Root
 ┣ 📂 ACUM_Sobat_project_git     → Source code utama Flutter App
 ┣ 📂 sobat_backend              → API utama (.NET Core)
 ┣ 📂 sobat_backend_job          → Background worker (job server)
 ┣ 📂 sobat_scheduler            → Scheduler service untuk cron/poin
 ┣ 📂 SyncPoinJob                → Sinkronisasi data poin antar sistem
 ┣ 📂 JWT / JwtHelperCLR         → Modul autentikasi & token helper
 ┣ 📜 sobat.aquaproof.jks        → Signing key Android (Play Store)
 ┣ 📜 upload_certificate.pem     → Sertifikat upload ke Play Console
 ┣ 📜 README.md                  → Dokumentasi proyek
 ┗ 📜 cara exec vers.txt         → Petunjuk build/execution
```

---
## 📂 Struktur Folder Utama Flutter
📦 sobat/
┣ 📂 android → Konfigurasi project Android (Gradle, signing, keystore, manifest).
┣ 📂 ios → Konfigurasi project iOS (Xcode project & plist settings).
┣ 📂 web → Build file untuk versi web (index.html, manifest.json, favicon, dll).
┣ 📂 linux / macos / windows → Folder untuk platform desktop (opsional).
┣ 📂 assets → Berisi resource statis seperti gambar, ikon, animasi, dan font.
┣ 📂 lib → Folder utama berisi seluruh source code aplikasi (controllers, models, UI, features, services).
┣ 📂 test → Unit test & widget test untuk memastikan fungsionalitas berjalan baik.
┣ 📂 tools → Skrip build atau utility tambahan untuk CI/CD atau pipeline.
┣ 📜 pubspec.yaml → File konfigurasi utama Flutter (dependencies, asset, fonts, dan versi SDK).
┣ 📜 pubspec.lock → Daftar dependency yang di-lock (versi pasti dari setiap package).
┣ 📜 analysis_options.yaml → Aturan linter dan pedoman coding standar.
┣ 📜 release-key.jks → File keystore Android untuk signing ke Google Play.
┣ 📜 .gitignore → Menentukan file/folder yang diabaikan Git (build, cache, dll).
┣ 📜 .metadata → Metadata internal Flutter untuk konfigurasi project.
┗ 📜 README.md → Dokumentasi utama project.
---

## 📱 Struktur Flutter App (`ACUM_Sobat_project_git/sobat/lib`)

```
lib/
 ┣ 📂 configs        → Konfigurasi global, endpoint, environment, dan pengaturan versi
 ┃ ┣ 📂 network      → Modul koneksi jaringan
 ┃ ┃ ┣ 📜 network_controller.dart  → Mengatur status koneksi online/offline
 ┃ ┃ ┣ 📜 network_gate.dart        → Gerbang middleware jaringan global
 ┃ ┃ ┗ 📜 network_off_screen.dart  → Tampilan saat koneksi terputus
 ┃ ┣ 📂 version      → Modul kontrol versi aplikasi
 ┃ ┃ ┣ 📜 update_required_page.dart → Halaman wajib update versi
 ┃ ┃ ┗ 📜 version_gate.dart         → Validasi versi minimum dari server
 ┃ ┣ 📜 app_pages.dart   → Daftar semua halaman (routing GetX)
 ┃ ┗ 📜 app_routes.dart  → Definisi nama route global
 ┣ 📂 constants      → Konstanta aplikasi (warna, teks, style)
 ┃ ┗ 📜 constant.dart → Kumpulan konstanta global aplikasi (warna utama, font, URL default)
 ┣ 📂 services       → Repository & API service
 ┃ ┣ 📜 api_client.dart         → Koneksi utama ke REST API backend
 ┃ ┣ 📜 app_update_service.dart → Mengecek versi terbaru aplikasi & update prompt
 ┃ ┗ 📜 fcm_helper.dart         → Konfigurasi Firebase Cloud Messaging (notifikasi push)
 ┣ 📂 widgets        → Komponen UI reusable
 ┃ ┣ 📜 app_overflow_menu.dart       → Menu overflow global aplikasi
 ┃ ┣ 📜 custom_bottom_navbar.dart    → Bottom navigation bar kustom
 ┃ ┣ 📜 logginbanner.dart            → Banner login atau pesan status
 ┃ ┣ 📜 onboarding_screen.dart       → Tampilan onboarding pertama kali
 ┃ ┣ 📜 pin_verif_service.dart       → Layanan verifikasi PIN / OTP
 ┃ ┣ 📜 poin_profile_bottombar.dart  → Bottom bar untuk halaman profil poin
 ┃ ┣ 📜 poin_profile_button.dart     → Tombol aksi pada halaman poin/profile
 ┃ ┣ 📜 refresh_wrapper.dart         → Wrapper untuk fitur pull-to-refresh
 ┃ ┗ 📜 voucher_scan_bottombar.dart  → Bottom bar khusus halaman scan voucher
 ┣ 📂 features       → Modul fitur utama aplikasi (modular architecture per fitur)
 ┃ ┣ 📂 f_auth       → Login, Register, Logout
 ┃ ┃ ┣ 📜 auth_controller.dart  → Logika autentikasi & validasi user
 ┃ ┃ ┣ 📜 auth_model.dart       → Model data user & token JWT
 ┃ ┃ ┣ 📜 auth_binding.dart     → Binding dependency GetX untuk auth
 ┃ ┃ ┗ 📜 auth_screen.dart      → UI halaman login & registrasi
 ┃ ┣ 📂 f_dashboard  → Beranda & ringkasan poin
 ┃ ┃ ┣ 📜 dashboard_controller.dart  → Logika dashboard & statistik
 ┃ ┃ ┣ 📜 dashboard_model.dart       → Model data ringkasan poin
 ┃ ┃ ┣ 📜 dashboard_binding.dart     → Binding GetX dashboard
 ┃ ┃ ┗ 📜 dashboard_screen.dart      → Tampilan utama dashboard
 ┃ ┣ 📂 f_poin       → Modul poin & histori poin
 ┃ ┃ ┣ 📜 poin_controller.dart   → Logika pengelolaan poin
 ┃ ┃ ┣ 📜 poin_model.dart        → Model data poin & histori transaksi
 ┃ ┃ ┣ 📜 poin_binding.dart      → Binding GetX untuk modul poin
 ┃ ┃ ┗ 📜 poin_screen.dart       → UI daftar poin & histori
 ┃ ┣ 📂 f_voucher    → Modul voucher & klaim hadiah
 ┃ ┃ ┣ 📜 voucher_controller.dart   → Logika klaim voucher & validasi
 ┃ ┃ ┣ 📜 voucher_model.dart        → Model data voucher aktif & histori klaim
 ┃ ┃ ┣ 📜 voucher_binding.dart      → Binding GetX untuk modul voucher
 ┃ ┃ ┗ 📜 voucher_screen.dart       → UI daftar voucher & tombol klaim
 ┃ ┣ 📂 f_catalog    → Modul katalog produk & promo
 ┃ ┃ ┣ 📜 catalog_controller.dart   → Mengambil data katalog & promo dari API
 ┃ ┃ ┣ 📜 catalog_model.dart        → Model data katalog & promo
 ┃ ┃ ┣ 📜 catalog_binding.dart      → Binding GetX untuk modul katalog
 ┃ ┃ ┗ 📜 catalog_screen.dart       → Tampilan katalog produk
 ┃ ┣ 📂 f_profile    → Modul profil pengguna
 ┃ ┃ ┣ 📜 profile_controller.dart   → Logika update profil & password
 ┃ ┃ ┣ 📜 profile_model.dart        → Model data profil pengguna
 ┃ ┃ ┣ 📜 profile_binding.dart      → Binding GetX profil
 ┃ ┃ ┗ 📜 profile_screen.dart       → UI tampilan & edit profil
 ┃ ┣ 📂 f_image      → Upload foto bukti pembelian
 ┃ ┃ ┣ 📜 image_controller.dart     → Logika upload & validasi file foto
 ┃ ┃ ┣ 📜 image_model.dart          → Model data hasil upload
 ┃ ┃ ┣ 📜 image_binding.dart        → Binding GetX upload image
 ┃ ┃ ┗ 📜 image_screen.dart         → UI form upload foto
 ┃ ┣ 📂 f_privacy    → Kebijakan privasi aplikasi
 ┃ ┃ ┣ 📜 privacy_screen.dart       → Tampilan halaman kebijakan privasi
 ┃ ┣ 📂 f_tnc        → Syarat & ketentuan
 ┃ ┃ ┣ 📜 tnc_screen.dart            → Halaman Terms & Conditions
 ┃ ┣ 📂 f_aboutus    → Tentang aplikasi & perusahaan
 ┃ ┃ ┣ 📜 aboutus_screen.dart        → Tampilan halaman tentang aplikasi
 ┃ ┣ 📂 f_splash     → Halaman splash & inisialisasi awal
 ┃ ┃ ┣ 📜 splash_controller.dart     → Logika loading awal & routing otomatis
 ┃ ┃ ┣ 📜 splash_binding.dart        → Binding GetX splash
 ┃ ┃ ┗ 📜 splash_screen.dart         → Tampilan splash screen
 ┃ ┗ 📂 f_faq        → Modul FAQ (Frequently Asked Questions)
 ┃   ┣ 📜 faq_controller.dart        → Mengatur daftar pertanyaan umum
 ┃   ┣ 📜 faq_model.dart             → Model data pertanyaan & jawaban
 ┃   ┣ 📜 faq_binding.dart           → Binding GetX FAQ
 ┃   ┗ 📜 faq_screen.dart            → Tampilan daftar pertanyaan
 ┗ 📜 main.dart      → Entry point aplikasi
```

---
## 📂 Struktur Folder Utama Backend
📦 sobat_backend/
┣ 📂 Controllers → Kumpulan endpoint utama API (setiap modul punya controller sendiri)
┃ ┣ 📜 AboutUsController.cs → Menyediakan data halaman "Tentang Kami"
┃ ┣ 📜 AppConfigController.cs → Mengatur konfigurasi umum aplikasi
┃ ┣ 📜 AppUserAuthController.cs → Login/registrasi pengguna
┃ ┣ 📜 AuthController.cs → JWT authentication & token refresh
┃ ┣ 📜 FAQController.cs → Data pertanyaan umum
┃ ┣ 📜 ImageController.cs → Upload & download bukti pembelian
┃ ┣ 📜 MainController.cs → Endpoint utama pengujian koneksi / versi API
┃ ┣ 📜 PointController.cs → Pengelolaan poin & histori transaksi
┃ ┣ 📜 ProductController.cs → Data katalog produk
┃ ┣ 📜 ProfileController.cs → Update & tampilkan profil user
┃ ┣ 📜 PrivacyController.cs → Kebijakan privasi
┃ ┣ 📜 TermAndConditionController.cs → Halaman syarat & ketentuan
┃ ┗ 📜 VoucherController.cs → Klaim & daftar voucher pengguna
┣ 📂 Data → Context database Entity Framework
┃ ┣ 📜 AppDbContext.cs → Koneksi utama database SOBAT
┃ ┣ 📜 LocalDbContext.cs → Context database lokal (cache/sinkronisasi)
┃ ┗ 📜 WADbContext.cs → Context database WhatsApp (notifikasi)
┣ 📂 Helpers → Utility & service tambahan
┃ ┣ 📜 AyoConnectServices.cs → Integrasi ke API eksternal
┃ ┣ 📜 Encryptor.cs → Enkripsi & dekripsi data sensitif
┃ ┣ 📜 FcmServices.cs → Firebase Cloud Messaging service
┃ ┣ 📜 firebase-service.json → Konfigurasi Firebase server key
┃ ┣ 📜 ImageHelpers.cs → Manipulasi & validasi gambar
┃ ┣ 📜 MailService.cs → Pengiriman email (SMTP)
┃ ┣ 📜 PageResult.cs → Paging response standar
┃ ┣ 📜 SessionAuth.cs → Session & token validator
┃ ┣ 📜 TokenHelper.cs → Pembuatan & validasi JWT
┃ ┗ 📜 WaServices.cs → Layanan pesan WhatsApp API
┣ 📂 Models → DTO & Entity untuk komunikasi data
┃ ┣ 📜 M_SOB_* → Model entity utama untuk tabel-tabel SOBAT (USER, CUST, POINT, VOUCHER, dsb)
┃ ┣ 📜 *Dto.cs → Data Transfer Object untuk request/response API
┃ ┣ 📜 MailSettings.cs → Konfigurasi SMTP server
┃ ┗ 📜 NotificationDto.cs → Model data notifikasi
┣ 📂 Pages → Razor Pages untuk tampilan admin / internal tools
┃ ┣ 📂 About, AppUser, Customers, Dashboard, FAQ, Katalog, Point, Voucher, dll.
┃ ┣ 📜 Index.cshtml → Halaman utama admin dashboard
┃ ┣ 📜 login.cshtml → Halaman login internal
┃ ┣ 📜 logout.cshtml → Logout handler
┃ ┣ 📜 _ViewImports.cshtml → Import global Razor view
┃ ┗ 📜 _ViewStart.cshtml → Konfigurasi layout global
┣ 📂 Workers → Background task processing
┃ ┗ 📜 EmailAdminWorker.cs → Worker service untuk pengiriman email otomatis
┣ 📜 appsettings.json → Konfigurasi environment & koneksi database
┣ 📜 Program.cs → Entry point ASP.NET Core Web API
┗ 📜 readme.md → Dokumentasi backend

---
## ⚙️ Tech Stack

### 🖥️ Frontend
- **Flutter 3.x**
- **Dart**
- **GetX** – State management  
- **Dio** – HTTP client  
- **Shared Preferences** – Local storage  
- **Firebase FCM** – Push notification  
- **Camera / Image Picker** – Upload foto  

### 🧩 Backend
- **ASP.NET Core 8**
- **Entity Framework Core**
- **SQL Server**
- **JWT Authentication**
- **Hangfire / Scheduler Service**
- **Background Jobs (sobat_backend_job, sobat_scheduler, sobat_worker)**

---

## 🚀 Cara Menjalankan Aplikasi Flutter

1. Clone repository  
   ```bash
   git clone https://github.com/<username>/ACUM_Sobat_project_git.git
   ```

2. Masuk ke folder aplikasi  
   ```bash
   cd ACUM_Sobat_project_git/sobat
   ```

3. Install dependencies  
   ```bash
   flutter pub get
   ```

4. Jalankan aplikasi  
   ```bash
   flutter run
   ```

---

## 🔐 Signing & Build (Android)

File tanda tangan (`sobat.aquaproof.jks`) dan sertifikat (`upload_certificate.pem`) digunakan untuk build Play Store.

### Contoh konfigurasi `android/key.properties`
```properties
storePassword=<password>
keyPassword=<password>
keyAlias=sobat
storeFile=../sobat.aquaproof.jks
```

### Build release AAB
```bash
flutter build appbundle --release
```

---

## 🧠 Backend Overview

### 🔸 sobat_backend
API utama berbasis .NET Core:
- Autentikasi JWT  
- Manajemen user, poin, dan voucher  
- Upload bukti pembelian  
- Push notifikasi FCM  
- Koneksi langsung ke BC365  

### 🔸 sobat_backend_job
Menjalankan batch job & sinkronisasi poin otomatis.

### 🔸 sobat_scheduler
Service terjadwal untuk reset poin, reminder, dan update promo.

### 🔸 SyncPoinJob
Sinkronisasi poin antar sistem BC365 ↔ SOBAT.

---

## 🗂️ Version Control & Branching

Gunakan struktur branch berikut:
- `main` → versi stabil (produksi)
- `develop` → versi pengembangan aktif
- `feature/*` → pengembangan fitur baru
- `hotfix/*` → perbaikan cepat untuk produksi

### Contoh format commit
```
feat: tambah halaman profil pengguna
fix: perbaiki bug login gagal (token expired)
refactor: ubah struktur folder f_auth
```

## 🧾 Lisensi

© 2025 PT Inter Aneka Lestari Kimia  
All rights reserved.  
Dilarang memperbanyak, memodifikasi, atau mendistribusikan ulang tanpa izin tertulis.

---

## 👥 Kontributor

- **ICT Developer Team – PT Inter Aneka Lestari Kimia**  
- **Support:** Backend & Mobile Developer Team

