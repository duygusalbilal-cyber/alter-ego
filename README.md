# ALTER EGO - Windows Masaüstü AI Persona & Kalıcı Hafıza Merkezi

.NET 8 WPF, SQLite ve Windows DPAPI şifrelemesi kullanan çoklu karakter (persona) tabanlı yapay zekâ masaüstü uygulaması.

## Özellikler
- **Çoklu Persona Yönetimi:** Özel isim, rol, iletişim tonu ve sistem talimatıyla sınırsız karakter oluşturma.
- **Kalıcı Hafıza & Sohbet Geçmişi:** Her karakter için izole SQLite veritabanı kayıtları.
- **Güvenli API Anahtarı:** Windows DPAPI (`ProtectedData`) ile kullanıcı bazlı şifreli saklama.
- **Standalone EXE:** .NET Runtime gerektirmeyen tek dosyalı (`Self-Contained Single-File`) Windows çalıştırılabilir çıktısı.
