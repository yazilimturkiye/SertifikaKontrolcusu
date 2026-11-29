using System; //yazilimturkiye.com 03.07.2021 Tüm hakları saklıdır.
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using CertificateChecker.Models;
using System.Net.Http;
using System.IO;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.Asn1.X509;

namespace CertificateChecker.Services
{
    public class AiaValidationService
    {
        private static readonly HttpClient _httpClient = CreateHttpClient();
        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("CertificateChecker/1.0");
            return client;
        }
        public CertificateFileInfo ValidatedIssuerFile { get; private set; }
        public List<VerificationCheckResult> Validate(X509Certificate2 certificate,IEnumerable<string> aiaUrls) // AIA doğrulama metodu ------------------------------------------------------
        {
            ValidatedIssuerFile = null;
            var results = new List<VerificationCheckResult>();
            if (certificate == null)
            {
                results.Add(CreateResult("ERROR", "Certificate is null.", "-"));
                return results;
            }
            var urls = (aiaUrls ?? Enumerable.Empty<string>()).Where(url => !string.IsNullOrWhiteSpace(url)).Select(url => url.Trim()).Where(url => url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)|| url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (urls.Count == 0)
            {
                results.Add(CreateResult("WARNING","No HTTP/HTTPS CA Issuers AIA URL found.","-"));
                return results;
            }
            foreach (string url in urls)
            {
                try
                {
                    using (var issuerCertificate = DownloadIssuerCertificate(url))
                    {
                        bool valid = VerifyIssuer(certificate, issuerCertificate);
                        if (valid)
                        {
                            ValidatedIssuerFile = new CertificateFileInfo
                            {
                                FileName = "AIA_Issuer.cer",
                                CommonName = issuerCertificate.GetNameInfo(X509NameType.SimpleName, false),
                                Subject = issuerCertificate.Subject,
                                FileExtension = ".cer",
                                FileData = issuerCertificate.RawData,
                                Description = "Validated AIA issuer certificate"
                            };
                        }
                        results.Add(CreateResult(valid ? "OK" : "ERROR",valid? "Issuer certificate downloaded and signature verified.": "Downloaded certificate is not a valid issuer of the selected certificate.",url));
                    }
                }
                catch (Exception ex)
                {
                    results.Add(CreateResult("ERROR","AIA issuer retrieval or validation failed: " + ex.Message,url));
                }
            }
            return results;
        }
        private static byte[] GetAuthorityKeyIdentifier(Org.BouncyCastle.X509.X509Certificate certificate) // Authority Key Identifier uzantısını almak için yardımcı metot
        {
            var extension = certificate.GetExtensionValue(X509Extensions.AuthorityKeyIdentifier);
            if (extension == null)
                return null;
            var aki = AuthorityKeyIdentifier.GetInstance(Org.BouncyCastle.Asn1.Asn1Object.FromByteArray(extension.GetOctets()));
            return aki.GetKeyIdentifier();
        }
        private static byte[] GetSubjectKeyIdentifier(Org.BouncyCastle.X509.X509Certificate certificate) // Subject Key Identifier uzantısını almak için yardımcı metot
        {
            var extension = certificate.GetExtensionValue(X509Extensions.SubjectKeyIdentifier);
            if (extension == null)
                return null;
            var ski = SubjectKeyIdentifier.GetInstance(Org.BouncyCastle.Asn1.Asn1Object.FromByteArray(extension.GetOctets()));
            return ski.GetKeyIdentifier();
        }
        private static X509Certificate2 DownloadIssuerCertificate(string url) // AIA URL'sinden sertifika indirmek için yardımcı metot
        {
            byte[] data = _httpClient.GetByteArrayAsync(url).GetAwaiter().GetResult();
#pragma warning disable SYSLIB0057
            var collection = new X509Certificate2Collection();
            try
            {
                collection.Import(data);
            }
            catch
            {
                return X509CertificateLoader.LoadCertificate(data);
            }
#pragma warning restore SYSLIB0057
            if (collection.Count == 0)
                throw new InvalidDataException("No certificate found at AIA URL.");
            return X509CertificateLoader.LoadCertificate(collection[0].RawData);
        }
        private static bool VerifyIssuer(X509Certificate2 certificate,X509Certificate2 issuerCertificate) // Sertifikanın imzasını doğrulamak için yardımcı metot
        {
            if (!string.Equals(certificate.Issuer,issuerCertificate.Subject,StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            var parser = new X509CertificateParser();
            var childBc = parser.ReadCertificate(certificate.RawData);
            var issuerBc = parser.ReadCertificate(issuerCertificate.RawData);
            byte[] aki = GetAuthorityKeyIdentifier(childBc);
            byte[] ski = GetSubjectKeyIdentifier(issuerBc);
            if (aki != null && ski != null && !aki.SequenceEqual(ski))
            {
                return false;
            }
            try
            {
                childBc.Verify(issuerBc.GetPublicKey());
                return true;
            }
            catch
            {
                return false;
            }
        }
        private static VerificationCheckResult CreateResult(string status,string description,string source) // Doğrulama sonucu oluşturmak için yardımcı metot
        {
            return new VerificationCheckResult
            {
                Component = "AIA",Status = status,Description = description,Source = source
            };
        }
    }
}