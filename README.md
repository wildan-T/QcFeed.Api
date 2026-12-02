# QcFeed.Api

ASP.NET Core 8 Web API untuk database `QCFeedDB` (skrip: qc_feed_db_snake_case.sql).

## Menjalankan
1. Jalankan skrip SQL, lalu sesuaikan `ConnectionStrings:Default` dan `Jwt:Key` di `appsettings.json`
   (di produksi pakai `dotnet user-secrets` atau environment variable, jangan commit kunci).
2. Buat hash password (PBKDF2-SHA256, format Django):
   `dotnet run -- hash "PasswordAnda"`
3. Tambahkan user:
   ```sql
   INSERT dbo.master_user (pic_name, email, password, user_type, roles)
   VALUES (N'Andi', 'andi@perusahaan.com', '<hash dari langkah 2>', 'qc', 'qc');
   ```
4. `dotnet run`, buka `/swagger`, login lewat `POST /auth/login`, lalu klik Authorize dan tempel token.

## Endpoint
- POST /auth/login
- GET/POST /feed-performances (filter: from, to, feedCode, po, status, page, pageSize)
- GET/PUT/DELETE /feed-performances/{id}
- PATCH /feed-performances/{id}/status

## Standar mutu
Di `appsettings.json` bagian `Standards`. `PdiMin: null` berarti PDI belum dinilai
(standar tergantung bentuk pakan, ditentukan nanti).
