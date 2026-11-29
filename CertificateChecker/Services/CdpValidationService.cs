using System; //yazilimturkiye.com 03.07.2021 Tüm hakları saklıdır.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography.X509Certificates;
using CertificateChecker.Models;
using Org.BouncyCastle.X509;

namespace CertificateChecker.Services
{
    public class CdpValidationService
    {
        private static readonly HttpClient _httpClient = CreateHttpClient();
        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("CertificateChecker/1.0");
            return client;
        }
        public CertificateFileInfo ValidatedCrlFile { get; private set; }
        public VerificationCheckResult Validate(X509Certificate2 certificate,IEnumerable<string> cdpUrls) // CDP doğrulama metodu ------------------------------------------------------
        {
            ValidatedCrlFile = null;
            if (certificate == null)
            {
                return CreateResult("ERROR","Certificate is null.","-");
            }
            try
            {
                var urls = (cdpUrls ?? Enumerable.Empty<string>()).Where(url => !string.IsNullOrWhiteSpace(url)).Select(url => url.Trim()).Where(url =>!url.Equals("No URI found", StringComparison.OrdinalIgnoreCase) &&!url.Equals("Not Found", StringComparison.OrdinalIgnoreCase) &&!url.StartsWith("ldap://", StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (urls.Count == 0)
                {
                    return CreateResult("WARNING","CDP not available.","-");
                }
                bool anyCrlDownloaded = false;
                var crlParser = new X509CrlParser();
                var certificateParser = new X509CertificateParser();
                foreach (string url in urls)
                {
                    try
                    {
                        bool isHttp =url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
                        bool isFile = url.StartsWith("file://", StringComparison.OrdinalIgnoreCase);
                        if (!isHttp && !isFile)
                            continue;
                        byte[] crlBytes;
                        if (isFile)
                        {
                            crlBytes = File.ReadAllBytes(new Uri(url).LocalPath);
                        }
                        else
                        {
                            crlBytes = _httpClient.GetByteArrayAsync(url).GetAwaiter().GetResult();
                        }
                        if (crlBytes == null || crlBytes.Length == 0)
                            continue;
                        anyCrlDownloaded = true;
                        var crl = crlParser.ReadCrl(crlBytes);
                        Org.BouncyCastle.X509.X509Certificate issuerCertificate = null;
                        using (var chain = new X509Chain())
                        {
                            chain.ChainPolicy.RevocationMode =X509RevocationMode.NoCheck;
                            chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
                            chain.Build(certificate);
                            foreach (X509ChainElement element in chain.ChainElements)
                            {
                                var candidate = certificateParser.ReadCertificate(element.Certificate.RawData);
                                if (candidate.SubjectDN.Equivalent(crl.IssuerDN))
                                {
                                    issuerCertificate = candidate;
                                    break;
                                }
                            }
                        }
                        if (issuerCertificate == null)
                        {
                            continue;
                        }
                        try
                        {
                            crl.Verify(issuerCertificate.GetPublicKey());
                        }
                        catch
                        {
                            return CreateResult("ERROR","CRL signature is invalid.",url);
                        }
                        DateTime now = DateTime.UtcNow;
                        if (crl.NextUpdate.HasValue && crl.NextUpdate.Value.ToUniversalTime() < now)
                        {
                            return CreateResult("WARNING","CRL has expired.",url);
                        }
                        if (crl.ThisUpdate.ToUniversalTime() > now)
                        {
                            return CreateResult("WARNING","CRL ThisUpdate is in the future.",url);
                        }
                        ValidatedCrlFile = new CertificateFileInfo
                        {
                            FileName = "Certificate_Revocation_List.crl",CommonName = crl.IssuerDN.ToString(),Subject ="CRL Issuer: " + crl.IssuerDN + "\r\n" +"This Update: " + crl.ThisUpdate.ToLocalTime() + "\r\n" +"Next Update: " +(crl.NextUpdate.HasValue? crl.NextUpdate.Value.ToLocalTime().ToString(): "Not specified"),
                            FileExtension = ".crl",
                            FileData = crlBytes,
                            Description = "Verified Certificate Revocation List"
                        };
                        var serialNumber = new Org.BouncyCastle.Math.BigInteger(certificate.SerialNumber,16);
                        var revokedCertificate = crl.GetRevokedCertificate(serialNumber);
                        if (revokedCertificate != null)
                        {
                            return CreateResult("ERROR","Certificate revoked.",url);
                        }
                        return CreateResult("OK","CRL signature and certificate status verified.",url);
                    }
                    catch
                    {
                        continue;
                    }
                }
                if (!anyCrlDownloaded)
                {
                    return CreateResult("WARNING","CRL could not be downloaded from the available CDP addresses.","-");
                }
                return CreateResult("WARNING","A CRL was downloaded, but its issuer could not be verified.","-");
            }
            catch (Exception ex)
            {
                return CreateResult("ERROR","Unexpected CRL validation error: " + ex.Message,"-");
            }
        }
        private static VerificationCheckResult CreateResult(string status,string description,string source) // Sonuç oluşturma metodu ------------------------------------------------------
        {
            return new VerificationCheckResult
            {
                Component = "CDP",
                Status = status,
                Description = description,
                Source = source
            };
        }
    }
}