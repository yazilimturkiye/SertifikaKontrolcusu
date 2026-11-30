using CertificateChecker.Models; //yazilimturkiye.com 03.07.2021 Tüm hakları saklıdır.
using CertificateChecker.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SQLite;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace CertificateChecker
{
    public partial class CA_Verification_UserControl : UserControl
    {
        private int _validationRequestId;
        private class CAValidationResult
        {
            public List<VerificationCheckResult> Results { get; set; }
            public CertificateFileInfo CrlFile { get; set; }
            public CertificateFileInfo AiaFile { get; set; }
            public CertificateFileInfo OcspResponderFile { get; set; }
            public CertificateFileInfo OcspResponseFile { get; set; }
            public string CrlStatus { get; set; }
            public string AiaStatus { get; set; }
            public string OcspStatus { get; set; }
            public string OverallStatus { get; set; }
            public string OverallMessage { get; set; }
        }
        private readonly SecurityAnalysisService _securityAnalysisService = new SecurityAnalysisService();
        private CertificateFileInfo _ocspResponseFile;
        private CertificateFileInfo _ocspResponderFile;
        private readonly CdpValidationService _cdpService = new CdpValidationService();
        private readonly AiaValidationService _aiaService = new AiaValidationService();
        private readonly OcspValidationService _ocspService = new OcspValidationService();
        private readonly CertificateFileService _fileService = new CertificateFileService();
        private CertificateFileInfo _crlFile;
        private CertificateFileInfo _aiaFile;
        private readonly CertificateParsingService _certificateParsingService = new CertificateParsingService();
        public CA_Verification_UserControl()
        {
            InitializeComponent();
            LoadCATreeView();
            SetupToolTips();
            this.Load += (s, e) =>
            {
                (this.ParentForm as Form1)?.SetPageTitle("Verification >  Certification Authority Verification");
            };
        }
        private readonly ImportRootCA _importRootCA = new ImportRootCA();
        private readonly Dictionary<int, CARecord> _caCertificates = new Dictionary<int, CARecord>();
        private readonly Dictionary<int, List<int>> _caChildren = new Dictionary<int, List<int>>();
        private bool _isFilteringTree = false;
        private readonly DeleteRootCA _deleteRootCA = new DeleteRootCA();
        private class CARecord
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Type { get; set; }
        }
        private void ClearCAInformation() // Sertifika bilgilerini temizleyen metot. ---------------------------------------------------------
        {
            Textbox_Verilen.Clear();
            Textbox_Veren.Clear();
            TextBox_aki.Clear();
            TextBox_ski.Clear();
            Textbox_Serino.Clear();
            Textbox_Usage.Clear();
            Textbox_Constraints.Clear();
            Textbox_Baslangic.Clear();
            Textbox_Bitis.Clear();
            Textbox_Algoritma.Clear();
            TextBox_Publickey.Clear();
            TextBox_Thumbprint.Clear();
            TextBox_Policy.Clear();
            TextBox_CRL.Clear();
            TextBox_AIA.Clear();
            TextBox_OCSP.Clear();
            Button_CPS.Enabled = false;
            Button_Result_Recheck.Enabled = false;
        }
        private void SetupToolTips() // UI öğeleri için araç ipuçlarını ayarlayan metot. ---------------------------------------------------------
        {
            toolTip1.SetToolTip(Button_CPS, "Open the Certificate Practice Statement (CPS).");
            toolTip1.SetToolTip(Textbox_Verilen, "Displays the certificate subject information.");
            toolTip1.SetToolTip(Textbox_Veren, "Displays the certificate issuer information.");
            toolTip1.SetToolTip(TextBox_aki, "Displays the Authority Key Identifier.");
            toolTip1.SetToolTip(TextBox_ski, "Displays the Subject Key Identifier.");
            toolTip1.SetToolTip(Textbox_Serino, "Displays the certificate serial number.");
            toolTip1.SetToolTip(Textbox_Usage, "Displays the permitted key usage purposes.");
            toolTip1.SetToolTip(Textbox_Constraints, "Displays the certificate basic constraints.");
            toolTip1.SetToolTip(Textbox_Baslangic, "Displays the certificate validity start date.");
            toolTip1.SetToolTip(Textbox_Bitis, "Displays the certificate expiration date.");
            toolTip1.SetToolTip(Textbox_Algoritma, "Displays the certificate signature algorithm.");
            toolTip1.SetToolTip(TextBox_Publickey, "Displays the public key algorithm and size.");
            toolTip1.SetToolTip(TextBox_Thumbprint, "Displays the certificate thumbprint.");
            toolTip1.SetToolTip(TextBox_Policy, "Displays the certificate policy information.");
            toolTip1.SetToolTip(listView_VerificationDetail, "Displays certificate validation results.");
            toolTip1.SetToolTip(listView_SecurityAnalysis, "Displays potential certificate security issues.");
            toolTip1.SetToolTip(TextBox_CRL, "Displays the Certificate Revocation List distribution points.");
            toolTip1.SetToolTip(button_crl_downloader, "Download the Certificate Revocation List.");
            toolTip1.SetToolTip(TextBox_AIA, "Displays the Authority Information Access extensions.");
            toolTip1.SetToolTip(button_aia_downloader, "Download the CA certificate from the AIA address.");
            toolTip1.SetToolTip(TextBox_OCSP, "Displays the OCSP responder addresses.");
            toolTip1.SetToolTip(button_ocsp_downloader, "Download the OCSP response.");
            toolTip1.SetToolTip(Textbox_Durum, "Displays the overall certificate validation result.");
            toolTip1.SetToolTip(Button_Result_Recheck, "Recheck the overall certificate status.");
            toolTip1.SetToolTip(button_CRLFileView, "View the CRL file.");
            toolTip1.SetToolTip(button_OCSPCertView, "View the OCSP responder certificate.");
            toolTip1.SetToolTip(button_AIACertView, "View CA certificate from the AIA address.");
            toolTip1.SetToolTip(button_ImportCA, "Import a CA certificate into the certificate store.");
            toolTip1.SetToolTip(button_DeleteCA, "Remove the selected CA certificate.");
            toolTip1.SetToolTip(button_ExportCA, "Export the selected CA certificate.");
            toolTip1.SetToolTip(TextBox_SearchCA, "Search for a Certificate Authority by name.");
            toolTip1.SetToolTip(Label_SearchCA, "Search for a Certificate Authority.");
        }
        private void SetValidationPicture(PictureBox pictureBox, string status) // Sertifika doğrulama durumuna göre PictureBox'a uygun resim atayan metot. ---------------------------------------------------------
        {
            switch (status?.ToUpperInvariant())
            {
                case "OK":
                    pictureBox.Image = Properties.Resources.ok;
                    break;
                case "ERROR":
                    pictureBox.Image = Properties.Resources.error;
                    break;
                case "WARNING":
                    pictureBox.Image = Properties.Resources.warning;
                    break;
                default:
                    pictureBox.Image = null;
                    break;
            }
            pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
        }
        private void LoadSecurityAnalysis(X509Certificate2 certificate) // Sertifika güvenlik analizini yükleyen metot. ---------------------------------------------------------
        {
            var results = _securityAnalysisService.Analyze(certificate);
            listView_SecurityAnalysis.BeginUpdate();
            try
            {
                listView_SecurityAnalysis.Items.Clear();

                foreach (var result in results)
                {
                    var item = new ListViewItem(result.Component);
                    item.SubItems.Add(result.Status);
                    item.SubItems.Add(result.Description);
                    item.UseItemStyleForSubItems = false;
                    switch (result.Status.ToUpperInvariant())
                    {
                        case "OK":
                            item.SubItems[1].ForeColor = Color.Green;
                            break;
                        case "WARNING":
                        case "REVIEW":
                            item.SubItems[1].ForeColor = Color.DarkOrange;
                            break;
                        case "CRITICAL":
                        case "ERROR":
                            item.SubItems[1].ForeColor = Color.Red;
                            break;
                        case "INFO":
                            item.SubItems[1].ForeColor = Color.DodgerBlue;
                            break;
                        default:
                            item.SubItems[1].ForeColor = Color.Gray;
                            break;
                    }
                    listView_SecurityAnalysis.Items.Add(item);
                }
            }
            finally
            {
                listView_SecurityAnalysis.EndUpdate();
            }
        }
        private async Task ValidateSelectedCAAsync(byte[] certificateBytes, CertificateDetails details, bool isRootCA, int requestId) // Seçili CA sertifikasını doğrulayan metot. ---------------------------------------------------------
        {
            _crlFile = null;
            _aiaFile = null;
            _ocspResponderFile = null;
            _ocspResponseFile = null;
            button_crl_downloader.Enabled = false;
            button_aia_downloader.Enabled = false;
            button_ocsp_downloader.Enabled = false;
            button_CRLFileView.Enabled = false;
            button_AIACertView.Enabled = false;
            button_OCSPCertView.Enabled = false;
            SetValidationPicture(pictureBox_CDP, null);
            SetValidationPicture(pictureBox_AIA, null);
            SetValidationPicture(pictureBox_OCSP, null);
            SetValidationPicture(PictureBox_Durum, null);
            listView_VerificationDetail.Items.Clear();
            Textbox_Durum.Text = "Certificate validation in progress...";
            try
            {
                CAValidationResult validation = await Task.Run(() =>
                {
                    return RunCAValidation(certificateBytes, details, isRootCA);
                });
                if (requestId != _validationRequestId)
                    return;
                _crlFile = validation.CrlFile;
                _aiaFile = validation.AiaFile;
                _ocspResponderFile = validation.OcspResponderFile;
                _ocspResponseFile = validation.OcspResponseFile;
                button_crl_downloader.Enabled = _crlFile != null;
                button_CRLFileView.Enabled = _crlFile != null;
                button_aia_downloader.Enabled = _aiaFile != null;
                button_AIACertView.Enabled = _aiaFile != null;
                button_ocsp_downloader.Enabled = _ocspResponseFile != null;
                button_OCSPCertView.Enabled = _ocspResponderFile != null;
                SetValidationPicture(pictureBox_CDP, validation.CrlStatus);
                SetValidationPicture(pictureBox_AIA, validation.AiaStatus);
                SetValidationPicture(pictureBox_OCSP, validation.OcspStatus);
                listView_VerificationDetail.BeginUpdate();
                try
                {
                    listView_VerificationDetail.Items.Clear();
                    foreach (var result in validation.Results)
                    {
                        var item = new ListViewItem(result.Component);
                        item.SubItems.Add(result.Status);
                        item.SubItems.Add(result.Description);
                        item.SubItems.Add(result.Source);
                        item.UseItemStyleForSubItems = false;
                        switch (result.Status.ToUpperInvariant())
                        {
                            case "OK":
                                item.SubItems[1].ForeColor = Color.Green;
                                break;

                            case "WARNING":
                                item.SubItems[1].ForeColor = Color.DarkOrange;
                                break;

                            case "ERROR":
                                item.SubItems[1].ForeColor = Color.Red;
                                break;
                        }
                        listView_VerificationDetail.Items.Add(item);
                    }
                }
                finally
                {
                    listView_VerificationDetail.EndUpdate();
                }
                Textbox_Durum.Text = validation.OverallMessage;
                SetValidationPicture(PictureBox_Durum, validation.OverallStatus);
            }
            catch (Exception ex)
            {
                if (requestId != _validationRequestId)
                    return;
                Textbox_Durum.Text = "Certificate validation failed.";
                SetValidationPicture(PictureBox_Durum, "ERROR");
                MessageBox.Show("Certificate validation failed:\r\n" + ex.Message, "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private bool IsTrustedRootCertificate(X509Certificate2 certificate) // Sertifikanın Windows Trusted Root Certification Authorities deposunda olup olmadığını kontrol eden metot. ---------------------------------------------------------
        {
            if (certificate == null)
                return false;
            string thumbprint = certificate.Thumbprint;
            StoreLocation[] locations = { StoreLocation.LocalMachine, StoreLocation.CurrentUser };
            foreach (StoreLocation location in locations)
            {
                using (var store = new X509Store(StoreName.Root, location))
                {
                    store.Open(OpenFlags.ReadOnly);
                    foreach (X509Certificate2 storedCertificate in store.Certificates)
                    {
                        using (storedCertificate)
                        {
                            if (string.Equals(storedCertificate.Thumbprint, thumbprint, StringComparison.OrdinalIgnoreCase))
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            return false;
        }
        private CAValidationResult RunCAValidation(byte[] certificateBytes, CertificateDetails details, bool isRootCA) // Seçili CA sertifikasını doğrulayan metot. ---------------------------------------------------------
        {
            using (X509Certificate2 certificate = X509CertificateLoader.LoadCertificate(certificateBytes))
            {
                var cdpService = new CdpValidationService();
                var aiaService = new AiaValidationService();
                var ocspService = new OcspValidationService();
                var results = new List<VerificationCheckResult>();
                var cdpResult = cdpService.Validate(certificate, details.CrlUrls);
                results.Add(cdpResult);
                var aiaResults = aiaService.Validate(certificate, details.AiaUrls);
                results.AddRange(aiaResults);
                var ocspResults = ocspService.Validate(certificate, details.OcspUrls);
                results.AddRange(ocspResults);
                bool certificateRevoked = results.Any(x => x.Component == "CDP" && x.Description.IndexOf("Certificate revoked.", StringComparison.OrdinalIgnoreCase) >= 0);
                bool hasCrlAddress = details.CrlUrls.Any(x => !string.IsNullOrWhiteSpace(x));
                bool hasAiaAddress = details.AiaUrls.Any(x => !string.IsNullOrWhiteSpace(x));
                bool hasOcspAddress = details.OcspUrls.Any(x => !string.IsNullOrWhiteSpace(x));
                bool hasRevocationAddress = hasCrlAddress || hasAiaAddress || hasOcspAddress;
                string overallStatus;
                string overallMessage;
                if (certificateRevoked)
                {
                    overallStatus = "ERROR";
                    overallMessage = "CA certificate has been revoked.";
                }
                else if (hasCrlAddress)
                {
                    if (cdpResult.Status == "OK")
                    {
                        overallStatus = "OK";
                        overallMessage = "CA certificate validation completed successfully.";
                    }
                    else
                    {
                        overallStatus = "WARNING";
                        overallMessage = "CA certificate validation could not be completed.";
                    }
                }
                else if (!hasRevocationAddress)
                {
                    bool isTrusted = isRootCA && IsTrustedRootCertificate(certificate);
                    if (isTrusted)
                    {
                        overallStatus = "OK";
                        overallMessage = "CA certificate validation completed successfully. " + "No revocation endpoints found. Root CA certificate " + "is installed in the Windows Trusted Root Certification Authorities store.";
                    }
                    else
                    {
                        overallStatus = "WARNING";
                        overallMessage = "CA certificate validation could not be completed. " + "No revocation endpoints found and the certificate " + "is not installed in the Windows Trusted Root Certification Authorities store.";
                    }
                }
                else
                {
                    overallStatus = "WARNING";
                    overallMessage = "CRL endpoint not found. AIA or OCSP information is available, " + "but revocation status could not be confirmed through CRL.";
                }
                return new CAValidationResult
                {
                    Results = results,
                    CrlFile = cdpService.ValidatedCrlFile,
                    AiaFile = aiaService.ValidatedIssuerFile,
                    OcspResponderFile = ocspService.ValidatedResponderFile,
                    OcspResponseFile = ocspService.ValidatedOcspResponseFile,
                    CrlStatus = cdpResult.Status,
                    AiaStatus = GetValidationStatus(aiaResults),
                    OcspStatus = GetValidationStatus(ocspResults),
                    OverallStatus = overallStatus,
                    OverallMessage = overallMessage
                };
            }
        }
        private static string GetValidationStatus(IEnumerable<VerificationCheckResult> results) // Doğrulama sonuçlarını değerlendirerek genel durumu belirleyen metot. ---------------------------------------------------------
        {
            var resultList = results.ToList();
            if (resultList.Any(x => x.Status == "ERROR"))
                return "ERROR";
            if (resultList.Any(x => x.Status == "WARNING"))
                return "WARNING";
            if (resultList.Any(x => x.Status == "OK"))
                return "OK";
            return "WARNING";
        }
        private void LoadCATreeView() // Sertifika otoritesi ağacını yükleyen metot. ---------------------------------------------------------
        {
            string dbPath = Path.Combine(Application.StartupPath, "Data", "CertificateAuthority.db");
            if (!File.Exists(dbPath))
            {
                MessageBox.Show("CA database not found:\n" + dbPath);
                return;
            }
            _caCertificates.Clear();
            _caChildren.Clear();
            string connectionString = $"Data Source={dbPath};Version=3;Read Only=True;";
            using (SQLiteConnection connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                string certificateQuery = @"SELECT certificate_id, display_name, certificate_type FROM ca_certificates ORDER BY certificate_id;";
                using (SQLiteCommand command = new SQLiteCommand(certificateQuery, connection))
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        CARecord certificate = new CARecord
                        {
                            Id = Convert.ToInt32(reader["certificate_id"]),
                            Name = reader["display_name"].ToString(),
                            Type = reader["certificate_type"].ToString()
                        };
                        _caCertificates[certificate.Id] = certificate;
                    }
                }
                string issuerQuery = @"SELECT certificate_id, issuer_certificate_id FROM certificate_issuers ORDER BY issuer_certificate_id, certificate_id;";
                using (SQLiteCommand command = new SQLiteCommand(issuerQuery, connection))
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int childId = Convert.ToInt32(reader["certificate_id"]);
                        int parentId = Convert.ToInt32(reader["issuer_certificate_id"]);
                        if (!_caCertificates.ContainsKey(childId) ||
                            !_caCertificates.ContainsKey(parentId))
                            continue;
                        if (!_caChildren.ContainsKey(parentId))
                            _caChildren[parentId] = new List<int>();
                        if (!_caChildren[parentId].Contains(childId))
                            _caChildren[parentId].Add(childId);
                    }
                }
            }
            ApplyCATreeFilter();
        }
        private void ApplyCATreeFilter() // Sertifika otoritesi ağacını filtreleyen metot. ---------------------------------------------------------
        {
            string searchText = TextBox_SearchCA.Text.Trim();
            _isFilteringTree = true;
            TreeView_CA.BeginUpdate();
            try
            {
                TreeView_CA.Nodes.Clear();
                TreeView_CA.Sorted = false;
                var roots = _caCertificates.Values.Where(x => x.Type.Equals("Root", StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.Id);
                foreach (CARecord root in roots)
                {
                    TreeNode rootNode = CreateFilteredNode(
                        root.Id,
                        searchText,
                        new HashSet<int>()
                    );
                    if (rootNode != null)
                        TreeView_CA.Nodes.Add(rootNode);
                }
            }
            finally
            {
                TreeView_CA.EndUpdate();
                _isFilteringTree = false;
            }
        }
        private TreeNode CreateFilteredNode(int certificateId, string searchText, HashSet<int> path) // Sertifika otoritesi ağacında filtreleme uygulayan ve uygun düğümleri oluşturan metot. ---------------------------------------------------------
        {
            if (path.Contains(certificateId))
                return null;
            if (!_caCertificates.TryGetValue(
                certificateId, out CARecord certificate))
                return null;
            path.Add(certificateId);
            bool isMatch = string.IsNullOrWhiteSpace(searchText) || certificate.Name.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0;
            TreeNode node = new TreeNode(certificate.Name)
            {
                Tag = certificate.Id
            };
            if (_caChildren.ContainsKey(certificateId))
            {
                foreach (int childId in _caChildren[certificateId].OrderBy(x => x))
                {
                    TreeNode childNode = CreateFilteredNode(
                        childId,
                        isMatch ? string.Empty : searchText,
                        path
                    );
                    if (childNode != null)
                        node.Nodes.Add(childNode);
                }
            }
            path.Remove(certificateId);
            if (!isMatch && node.Nodes.Count == 0)
                return null;
            return node;
        }
        private void AddCAChildren(TreeNode parentNode, int parentId, Dictionary<int, CARecord> certificates, Dictionary<int, List<int>> children, HashSet<int> path) // Sertifika otoritesi ağacında alt düğümleri ekleyen metot. ---------------------------------------------------------
        {
            if (!path.Add(parentId))
                return;
            if (children.ContainsKey(parentId))
            {
                foreach (int childId in children[parentId].OrderBy(x => x))
                {
                    if (path.Contains(childId))
                        continue;
                    CARecord child = certificates[childId];
                    TreeNode childNode = new TreeNode(child.Name)
                    {
                        Tag = child.Id
                    };
                    parentNode.Nodes.Add(childNode);
                    AddCAChildren(childNode, childId, certificates, children, path);
                }
            }
            path.Remove(parentId);
        }
        private async Task LoadSelectedCAAsync(int certificateId) // Seçili CA sertifikasını yükleyen metot. ---------------------------------------------------------
        {
            int requestId = ++_validationRequestId;
            string dbPath = Path.Combine(Application.StartupPath, "Data", "CertificateAuthority.db");
            string connectionString = $"Data Source={dbPath};Version=3;Read Only=True;";
            try
            {
                string certificateData;
                using (SQLiteConnection connection = new SQLiteConnection(connectionString))
                {
                    connection.Open();
                    using (SQLiteCommand command = new SQLiteCommand("SELECT certificate_data FROM ca_certificates WHERE certificate_id = @CertificateId;", connection))
                    {
                        command.Parameters.AddWithValue("@CertificateId", certificateId);
                        certificateData = command.ExecuteScalar()?.ToString();
                    }
                }
                if (string.IsNullOrWhiteSpace(certificateData))
                    return;
                byte[] certificateBytes = Convert.FromBase64String(certificateData);
                CertificateDetails details;
                bool isRootCA;
                using (X509Certificate2 certificate = X509CertificateLoader.LoadCertificate(certificateBytes))
                {
                    LoadSecurityAnalysis(certificate);
                    details = _certificateParsingService.Parse(certificate);
                    Button_Result_Recheck.Enabled = true;
                    isRootCA = _caCertificates.TryGetValue(certificateId, out CARecord selectedCA) && selectedCA.Type.Equals("Root", StringComparison.OrdinalIgnoreCase);
                    Textbox_Verilen.Text = details.Subject;
                    Textbox_Veren.Text = details.Issuer;
                    TextBox_aki.Text = details.AuthorityKeyIdentifier;
                    TextBox_ski.Text = details.SubjectKeyIdentifier;
                    Textbox_Serino.Text = details.SerialNumber;
                    Textbox_Usage.Text = details.KeyUsage;
                    Textbox_Constraints.Text = details.BasicConstraints;
                    Textbox_Baslangic.Text = certificate.NotBefore.ToString("dd.MM.yyyy HH:mm:ss");
                    Textbox_Bitis.Text = certificate.NotAfter.ToString("dd.MM.yyyy HH:mm:ss");
                    Textbox_Algoritma.Text = details.SignatureAlgorithm;
                    TextBox_Publickey.Text = details.PublicKeyInfo;
                    TextBox_Thumbprint.Text = certificate.Thumbprint;
                    TextBox_Policy.Text = details.CertificatePolicy;
                    string policyUrl = GetCertificatePolicyUrl(certificate);
                    Button_CPS.Enabled = !string.IsNullOrWhiteSpace(policyUrl);
                    TextBox_CRL.Text = details.CrlText;
                    TextBox_AIA.Text = details.AiaText;
                    TextBox_OCSP.Text = details.OcspText;
                }
                await ValidateSelectedCAAsync(certificateBytes, details, isRootCA, requestId);
            }
            catch (Exception ex)
            {
                if (requestId == _validationRequestId)
                {
                    MessageBox.Show("Certificate could not be loaded:\r\n" + ex.Message, "Certificate Authority", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        private async void TreeView_CA_AfterSelect(object sender, TreeViewEventArgs e) // Sertifika otoritesi ağacında bir düğüm seçildiğinde çağrılan metot. ---------------------------------------------------------
        {
            if (_isFilteringTree || e.Node?.Tag == null)
                return;
            int certificateId = Convert.ToInt32(e.Node.Tag);
            await LoadSelectedCAAsync(certificateId);
        }
        private string GetCertificatePolicyUrl(X509Certificate2 cert) // Sertifika politikasının URL'sini döndüren metot. ---------------------------------------------------------
        {
            foreach (var extension in cert.Extensions)
            {
                if (extension.Oid.Value == "2.5.29.32")
                {
                    var asnData = new AsnEncodedData(extension.Oid, extension.RawData);
                    string policies = asnData.Format(true);
                    var urlStartIndex = policies.IndexOf("http", StringComparison.OrdinalIgnoreCase);
                    if (urlStartIndex >= 0)
                    {
                        var urlEndIndex = policies.IndexOfAny(new char[] { ' ', '\n', '\r' }, urlStartIndex);
                        if (urlEndIndex > urlStartIndex)
                            return policies.Substring(urlStartIndex, urlEndIndex - urlStartIndex);
                        return policies.Substring(urlStartIndex).Trim();
                    }
                }
            }
            return null;
        }
        private void TextBox_SearchCA_TextChanged(object sender, EventArgs e) // Sertifika otoritesi ağacında arama kutusuna yazı yazıldığında çağrılan metot. ---------------------------------------------------------
        {
            ApplyCATreeFilter();
        }
        private void button_ImportCA_Click(object sender, EventArgs e) // Sertifika otoritesi içe aktarma butonuna tıklandığında çağrılan metot. ---------------------------------------------------------
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Import Certificate Authority";
                dialog.Filter = "Certificate Files (*.cer;*.crt;*.pem;*.der;*.p7b;*.p7c)|*.cer;*.crt;*.pem;*.der;*.p7b;*.p7c|" + "All Files (*.*)|*.*";
                dialog.Multiselect = true;
                if (dialog.ShowDialog() != DialogResult.OK)
                    return;
                try
                {
                    CAImportResult result = _importRootCA.ImportCertificates(dialog.FileNames);
                    if (result.Success)
                    {
                        LoadCATreeView();

                        MessageBox.Show(result.Message, "Import CA", MessageBoxButtons.OK, result.RejectedCount > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show(string.IsNullOrWhiteSpace(result.ErrorMessage) ? result.Message : result.ErrorMessage, "Import CA", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Import failed:\n" + ex.Message, "Import CA", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        private void button_DeleteCA_Click(object sender, EventArgs e) // Sertifika otoritesi silme butonuna tıklandığında çağrılan metot. ---------------------------------------------------------
        {
            if (TreeView_CA.SelectedNode == null || TreeView_CA.SelectedNode.Tag == null)
            {
                MessageBox.Show("Please select a certificate authority first.", "Delete CA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int certificateId = Convert.ToInt32(TreeView_CA.SelectedNode.Tag);
            string certificateName = TreeView_CA.SelectedNode.Text;
            DialogResult confirmation = MessageBox.Show("Are you sure you want to delete '" + certificateName + "'?\n\n" + "All subordinate certificate authorities under this certificate will also be deleted.\n\n" + "This operation cannot be undone.", "Confirm CA Deletion", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirmation != DialogResult.Yes)
                return;
            int deletedCount;
            string errorMessage;
            bool success = _deleteRootCA.DeleteCertificate(certificateId, out deletedCount, out errorMessage);
            if (!success)
            {
                MessageBox.Show("Certificate deletion failed:\n" + errorMessage, "Delete CA", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            ClearCAInformation();
            LoadCATreeView();
            MessageBox.Show(deletedCount + " certificate authority record(s) deleted successfully.", "Delete CA", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        private void button_ExportCA_Click(object sender, EventArgs e) // Sertifika otoritesi dışa aktarma butonuna tıklandığında çağrılan metot. ---------------------------------------------------------
        {
            if (TreeView_CA.SelectedNode == null || TreeView_CA.SelectedNode.Tag == null)
            {
                MessageBox.Show("Please select a certificate authority first.", "Export CA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int certificateId = Convert.ToInt32(TreeView_CA.SelectedNode.Tag);
            string certificateName = TreeView_CA.SelectedNode.Text;
            try
            {
                string dbPath = Path.Combine(Application.StartupPath, "Data", "CertificateAuthority.db");
                byte[] certificateData;
                using (SQLiteConnection connection = new SQLiteConnection($"Data Source={dbPath};Version=3;Read Only=True;"))
                {
                    connection.Open();
                    using (SQLiteCommand command = new SQLiteCommand("SELECT certificate_data FROM ca_certificates WHERE certificate_id = @id", connection))
                    {
                        command.Parameters.AddWithValue("@id", certificateId);
                        object value = command.ExecuteScalar();
                        if (value == null || value == DBNull.Value)
                            throw new InvalidOperationException("Certificate data could not be found.");
                        certificateData = Convert.FromBase64String(value.ToString());
                    }
                }
                using (SaveFileDialog dialog = new SaveFileDialog())
                {
                    dialog.Title = "Export Certificate Authority";
                    dialog.FileName = certificateName + ".cer";
                    dialog.Filter = "CER Certificate (*.cer)|*.cer|" + "CRT Certificate (*.crt)|*.crt|" + "DER Certificate (*.der)|*.der|" + "PEM Certificate (*.pem)|*.pem";
                    dialog.FilterIndex = 1;
                    dialog.AddExtension = true;
                    dialog.DefaultExt = "cer";
                    dialog.OverwritePrompt = true;
                    if (dialog.ShowDialog() != DialogResult.OK)
                        return;
                    byte[] outputData = certificateData;
                    string extension = Path.GetExtension(dialog.FileName).ToLowerInvariant();
                    if (extension == ".pem")
                    {
                        string base64 = Convert.ToBase64String(certificateData, Base64FormattingOptions.InsertLineBreaks);
                        string pem = "-----BEGIN CERTIFICATE-----" + Environment.NewLine + base64 + Environment.NewLine + "-----END CERTIFICATE-----" + Environment.NewLine;
                        outputData = Encoding.ASCII.GetBytes(pem);
                    }
                    File.WriteAllBytes(dialog.FileName, outputData);
                    MessageBox.Show("Certificate exported successfully.", "Export CA", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Certificate export failed:\n" + ex.Message, "Export CA", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void button_CRLFileView_Click(object sender, EventArgs e) // CRL dosyasını görüntüleme butonuna tıklandığında çağrılan metot. ---------------------------------------------------------
        {
            if (_crlFile == null)
                return;
            DialogResult result = MessageBox.Show("Certificate Revocation List:\r\n\r\n" + _crlFile.Subject + "\r\n\r\nDo you want to save this CRL?", "CRL Information", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (result == DialogResult.Yes)
                _fileService.SaveFile(_crlFile);
        }
        private void button_AIACertView_Click(object sender, EventArgs e) // AIA sertifikasını görüntüleme butonuna tıklandığında çağrılan metot. ---------------------------------------------------------
        {
            if (_aiaFile == null)
                return;
            DialogResult result = MessageBox.Show("Certificate Subject:\r\n\r\n" + _aiaFile.Subject + "\r\n\r\nDo you want to save this certificate?", "AIA Issuer Certificate", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (result == DialogResult.Yes)
                _fileService.SaveFile(_aiaFile);
        }
        private void button_OCSPCertView_Click(object sender, EventArgs e) // OCSP sertifikasını görüntüleme butonuna tıklandığında çağrılan metot. ---------------------------------------------------------
        {
            if (_ocspResponderFile == null)
                return;
            DialogResult result = MessageBox.Show("Certificate Subject:\r\n\r\n" + _ocspResponderFile.Subject + "\r\n\r\nDo you want to save this certificate?", "OCSP Responder Certificate", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (result == DialogResult.Yes)
                _fileService.SaveFile(_ocspResponderFile);
        }
        private void button_crl_downloader_Click(object sender, EventArgs e) // Sertifikanın Certificate Revocation List (CRL) uzantısını indiren metot. ---------------------------------------------------------
        {
            try
            {
                if (_crlFile == null)
                    return;
                _fileService.SaveFile(_crlFile);
            }
            catch (Exception ex)
            {
                MessageBox.Show("CRL download failed:\r\n" + ex.Message, "CRL Download", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void button_aia_downloader_Click(object sender, EventArgs e) // Sertifikanın Authority Information Access (AIA) uzantısını indiren metot. ---------------------------------------------------------
        {
            try
            {
                if (_aiaFile == null)
                    return;
                _fileService.SaveFile(_aiaFile);
            }
            catch (Exception ex)
            {
                MessageBox.Show("AIA certificate download failed:\r\n" + ex.Message, "AIA Download", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void button_ocsp_downloader_Click(object sender, EventArgs e) // Sertifikanın Online Certificate Status Protocol (OCSP) uzantısını indiren metot. ---------------------------------------------------------
        {
            try
            {
                if (_ocspResponseFile == null)
                    return;
                _fileService.SaveFile(_ocspResponseFile);
            }
            catch (Exception ex)
            {
                MessageBox.Show("OCSP response download failed:\r\n" + ex.Message, "OCSP Download", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void Button_CPS_Click(object sender, EventArgs e) // Sertifikanın Certificate Policies (CPS) uzantısındaki URL'yi açan metot. ---------------------------------------------------------
        {
            try
            {
                if (TreeView_CA.SelectedNode?.Tag == null)
                    return;
                int certificateId = Convert.ToInt32(TreeView_CA.SelectedNode.Tag);
                string dbPath = Path.Combine(Application.StartupPath, "Data", "CertificateAuthority.db");
                string certificateData;
                using (SQLiteConnection connection = new SQLiteConnection($"Data Source={dbPath};Version=3;Read Only=True;"))
                {
                    connection.Open();
                    using (SQLiteCommand command = new SQLiteCommand("SELECT certificate_data FROM ca_certificates WHERE certificate_id = @id", connection))
                    {
                        command.Parameters.AddWithValue("@id", certificateId);
                        certificateData = command.ExecuteScalar()?.ToString();
                    }
                }
                if (string.IsNullOrWhiteSpace(certificateData))
                    throw new InvalidOperationException("Certificate data could not be found.");
                using (X509Certificate2 cert = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(certificateData)))
                {
                    string policyUrl = GetCertificatePolicyUrl(cert);
                    if (!string.IsNullOrWhiteSpace(policyUrl) &&
                        Uri.TryCreate(policyUrl, UriKind.Absolute, out Uri uri) &&
                        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = uri.AbsoluteUri,
                            UseShellExecute = true
                        });
                    }
                    else
                    {
                        MessageBox.Show("No valid URL found in Certificate Policies field.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("An error occurred:\r\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void listView_VerificationDetail_KeyDown(object sender, KeyEventArgs e) // "Ctrl + C" tuş kombinasyonuna basıldığında çağrılan metot. ---------------------------------------------------------
        {
            if (e.Control && e.KeyCode == Keys.C)
            {
                var selectedItems = listView_VerificationDetail.SelectedItems;
                if (selectedItems.Count == 0)
                    return;
                var lines = new List<string>();
                foreach (ListViewItem item in selectedItems)
                {
                    lines.Add(string.Join("\t", item.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(subItem => subItem.Text)));
                }
                Clipboard.SetText(string.Join(Environment.NewLine, lines));
                e.Handled = true;
            }
        }
        private void listView_SecurityAnalysis_KeyDown(object sender, KeyEventArgs e) // "Ctrl + C" tuş kombinasyonuna basıldığında çağrılan metot. ---------------------------------------------------------
        {
            if (e.Control && e.KeyCode == Keys.C)
            {
                var selectedItems = listView_SecurityAnalysis.SelectedItems;
                if (selectedItems.Count == 0)
                    return;
                var lines = new List<string>();
                foreach (ListViewItem item in selectedItems)
                {
                    lines.Add(string.Join("\t", item.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(subItem => subItem.Text)));
                }
                Clipboard.SetText(string.Join(Environment.NewLine, lines));
                e.Handled = true;
            }
        }
        private async void Button_Result_Recheck_Click(object sender, EventArgs e) 
        {
            if (TreeView_CA.SelectedNode?.Tag == null)
                return;
            Button_Result_Recheck.Enabled = false;
            try
            {
                int certificateId = Convert.ToInt32(TreeView_CA.SelectedNode.Tag);
                await LoadSelectedCAAsync(certificateId);
            }
            finally
            {
                Button_Result_Recheck.Enabled = true;
            }
        }
    }
}
