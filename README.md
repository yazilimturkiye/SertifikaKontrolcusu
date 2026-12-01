# 🇹🇷 Sertifika Kontrolcüsü

**CertificateChecker**, C# ve .NET 10 kullanılarak geliştirilen, Windows
işletim sistemleri için ücretsiz ve açık kaynaklı bir dijital sertifika
inceleme, doğrulama ve güvenlik analiz uygulamasıdır.

Sistem yöneticileri, BT uzmanları, DevOps mühendisleri ve siber güvenlik
profesyonellerinin sertifika kaynaklı sorunları incelemesine yardımcı
olmak amacıyla geliştirilmiştir.

```{=html}
<p align="center">
```
`<img width="400" src="https://www.yazilimturkiye.com/wp-content/uploads/2021/08/SertifikaKontrolcusu.jpg" alt="CertificateChecker">`{=html}
```{=html}
</p>
```
## Özellikler

### 1. Dosya Tabanlı Sertifika Kontrolü

-   Desteklenen sertifika dosyalarını yükleme ve inceleme.
-   Subject, Issuer, Serial Number, Thumbprint ve geçerlilik tarihlerini
    görüntüleme.
-   Açık anahtar, imza algoritması ve Key Usage bilgilerini inceleme.
-   Sertifika geçerliliği ve güven zinciri bilgilerini değerlendirme.

### 2. SSL/TLS Kontrolü

-   Uzak sunuculara bağlanarak TLS sertifikalarını alma.
-   TLS protokol bilgilerini ve sunucu sertifikalarını inceleme.
-   Sertifika zinciri ve Windows güven doğrulaması.
-   CRL, AIA ve OCSP adresleri üzerinden sertifika kontrolleri.
-   Uzak sunucu sertifikaları üzerinde güvenlik analizi.

### 3. PEM/Base64 Kontrolü

-   PEM/Base64 formatındaki sertifikaları inceleme.
-   Sertifika bilgilerini ayrıştırma.
-   Sertifika doğrulama kontrollerini gerçekleştirme.

### 4. Sertifika Makamı (Certificate Authority) Kontrolü

-   Sertifika makamı sertifikalarını inceleme.
-   CA sertifikalarının özelliklerini ve ilgili uzantılarını analiz
    etme.
-   Sertifika makamı bilgilerini görüntüleme.

### 5. Sertifika Uzantıları ve Güvenlik Analizi

-   Subject Alternative Name (SAN)
-   Extended Key Usage (EKU)
-   Key Usage
-   Basic Constraints
-   Sertifika geçerlilik süresi
-   Açık anahtar ve imza algoritması bilgileri
-   Sertifika zinciri durumu

### 6. İptal ve Zincir Doğrulaması

-   CRL (Certificate Revocation List)
-   AIA (Authority Information Access)
-   OCSP (Online Certificate Status Protocol)
-   Windows sertifika altyapısı üzerinden zincir doğrulaması.

## Kullanılan Teknolojiler

  Bileşen                 Teknoloji
  ----------------------- -----------------------------------------------
  Programlama Dili        C#
  Framework               .NET 10
  Uygulama Türü           Windows Forms
  Sertifika İşlemleri     System.Security.Cryptography.X509Certificates
  Kriptografik İşlemler   BouncyCastle
  Veritabanı              SQLite
  Dağıtım                 Self-contained Windows x64

## Sistem Gereksinimleri

-   Windows x64
-   Self-contained kurulum paketi kullanıldığında ayrıca .NET 10 Runtime
    kurulumu gerekmez.
-   Uzak SSL/TLS, CRL, AIA ve OCSP kontrolleri için internet bağlantısı
    gerekir.

## Kurulum

1.  GitHub Releases bölümünden güncel sürümü indirin.
2.  CertificateChecker kurulum dosyasını çalıştırın.
3.  Kurulum sihirbazını tamamlayın.
4.  Uygulamayı başlatın.

Self-contained sürüm, çalışması için gereken .NET Runtime bileşenlerini
beraberinde getirir.

## Önemli Notlar

-   Sertifika doğrulama sonuçları; sertifika özelliklerine, güven
    yapılandırmasına ve ağ erişilebilirliğine bağlıdır.
-   CRL, AIA ve OCSP adresleri erişilemez durumda olabilir.
-   Sertifika zincirinin başarılı doğrulanması, her iptal kontrolü
    adresinin ayrıca başarıyla kontrol edildiği anlamına gelmez.
-   Uygulama sertifika inceleme ve teşhis amacıyla geliştirilmiştir.

## Lisans

CertificateChecker ücretsiz ve açık kaynaklı bir yazılımdır.

------------------------------------------------------------------------

# 🌍 Certificate Checker

**CertificateChecker** is a free and open-source Windows desktop
application developed with C# and .NET 10. It provides digital
certificate inspection, validation and security analysis capabilities
through a unified interface.

The application is designed to help system administrators, IT
professionals, DevOps engineers and cybersecurity professionals
investigate certificate-related issues.

```{=html}
<p align="center">
```
`<img width="400" src="https://www.yazilimturkiye.com/wp-content/uploads/2021/08/SertifikaKontrolcusu.jpg" alt="CertificateChecker">`{=html}
```{=html}
</p>
```
## Features

### 1. File Certificate Verification

-   Load and inspect supported certificate files.
-   Display Subject, Issuer, Serial Number, Thumbprint and validity
    dates.
-   Inspect public key, signature algorithm and Key Usage information.
-   Review certificate validity and trust chain information.

### 2. SSL/TLS Verification

-   Connect to remote servers and retrieve their TLS certificates.
-   Inspect TLS protocol information and server certificate details.
-   Analyze certificate chains and Windows trust validation results.
-   Perform certificate checks through CRL, AIA and OCSP endpoints.
-   Run security analysis on remote server certificates.

### 3. PEM/Base64 Verification

-   Inspect certificates provided in PEM/Base64 format.
-   Parse and display certificate information.
-   Perform certificate-related validation checks.

### 4. Certificate Authority Verification

-   Inspect Certificate Authority certificates.
-   Analyze CA certificate properties and relevant extensions.
-   Display Certificate Authority information.

### 5. Certificate Extensions and Security Analysis

-   Subject Alternative Name (SAN)
-   Extended Key Usage (EKU)
-   Key Usage
-   Basic Constraints
-   Certificate validity period
-   Public key and signature algorithm information
-   Certificate chain status

### 6. Revocation and Chain Validation

-   CRL (Certificate Revocation List)
-   AIA (Authority Information Access)
-   OCSP (Online Certificate Status Protocol)
-   Certificate chain validation using Windows certificate
    infrastructure.

## Technology Stack

  -----------------------------------------------------------------------------------
  Component                           Technology
  ----------------------------------- -----------------------------------------------
  Programming Language                C#

  Framework                           .NET 10

  Application Type                    Windows Forms

  Certificate Processing              System.Security.Cryptography.X509Certificates

  Cryptographic Operations            BouncyCastle

  Database                            SQLite

  Deployment                          Self-contained Windows x64
  -----------------------------------------------------------------------------------

## Requirements

-   Windows x64
-   No separate .NET 10 Runtime installation is required when using the
    self-contained release package.
-   Internet access is required for remote SSL/TLS, CRL, AIA and OCSP
    checks.

## Installation

1.  Download the latest release from the GitHub Releases section.
2.  Run the CertificateChecker installer.
3.  Complete the installation wizard.
4.  Launch CertificateChecker.

The self-contained release includes the required .NET runtime
components.

## Important Notes

-   Certificate validation results depend on certificate properties,
    trust configuration and network availability.
-   CRL, AIA and OCSP endpoints may be unavailable or unreachable.
-   Successful certificate chain validation does not necessarily mean
    that every revocation endpoint was checked successfully.
-   The application is intended for certificate inspection and
    diagnostic purposes.

## License

CertificateChecker is free and open-source software.
