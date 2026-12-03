using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Windows;
using ClosedXML.Excel;
using Microsoft.Win32;

namespace BTNetworkCheck;

public partial class MainWindow : Window
{
    public ObservableCollection<DeviceRow> Devices { get; } = new();

    public MainWindow()
    {
        InitializeComponent();
        DevicesGrid.ItemsSource = Devices;
        LoadSampleData();
    }

    private void LoadSampleData()
    {
        Devices.Clear();
        for (int i = 1; i <= 26; i++)
        {
            Devices.Add(new DeviceRow
            {
                No = i,
                Room = i <= 13 ? (i % 2 == 0 ? "Z09" : "Z11") : $"B{i:D2}",
                Class = $"{i:D2}",
                IP = "192.168.1." + (i + 50),
                PingStatus = "Ping Gönder",
                PingDuration = "None"
            });
        }
        FooterText.Text = $"Toplam: {Devices.Count} cihaz";
    }

    private async void PingButton_Click(object sender, RoutedEventArgs e)
    {
        PingButton.IsEnabled = false;
        var tasks = Devices.Select(async d =>
        {
            using var ping = new Ping();
            try
            {
                var reply = await ping.SendPingAsync(IPAddress.Parse(d.IP), 600);
                d.PingStatus = reply.Status == IPStatus.Success ? "Aktif" : "Yanıt Yok";
                d.PingDuration = reply.Status == IPStatus.Success ? $"{reply.RoundtripTime} ms" : "None";
            }
            catch
            {
                d.PingStatus = "Geçersiz IP";
                d.PingDuration = "None";
            }
        });
        await Task.WhenAll(tasks);

        RefreshArpTable();
        PingButton.IsEnabled = true;
        StatusText.Text = $"Tarama tamamlandı: {Devices.Count(d => d.PingStatus == "Aktif")} aktif";
        FooterText.Text = $"Toplam: {Devices.Count} | Aktif: {Devices.Count(d => d.PingStatus == "Aktif")}";
    }

    private void RefreshArpTable()
    {
        try
        {
            var process = Process.Start(new ProcessStartInfo("arp", "-a")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (process == null) return;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            foreach (var line in output.Split('\n'))
            {
                var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 3 || !IPAddress.TryParse(parts[0], out _)) continue;
                var device = Devices.FirstOrDefault(d => d.IP == parts[0]);
                if (device != null) device.MAC = parts[1].ToUpperInvariant();
            }
        }
        catch { }
    }

    private void Tabs_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (Tabs.SelectedItem is System.Windows.Controls.TabItem tab)
            StatusText.Text = tab.Header?.ToString();
    }

    private void OpenDevice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button button && button.Tag is string ip)
            OpenBrowser(ip);
    }

    private void OpenAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var device in Devices.Where(d => d.PingStatus == "Aktif"))
            OpenBrowser(device.IP);
    }

    private static void OpenBrowser(string ip)
    {
        if (IPAddress.TryParse(ip, out _))
            Process.Start(new ProcessStartInfo($"http://{ip}") { UseShellExecute = true });
    }

    private void SaveXlsx_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "Excel dosyası (*.xlsx)|*.xlsx", FileName = "BT-NetworkCheck.xlsx" };
        if (dialog.ShowDialog() != true) return;

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Cihazlar");
        sheet.Cell(1, 1).Value = "No";
        sheet.Cell(1, 2).Value = "ODA";
        sheet.Cell(1, 3).Value = "SINIF";
        sheet.Cell(1, 4).Value = "CIHAZ_SERİ";
        sheet.Cell(1, 5).Value = "OPS_SERİ";
        sheet.Cell(1, 6).Value = "IP";
        sheet.Cell(1, 7).Value = "MAC";
        sheet.Cell(1, 8).Value = "Ping Süresi";
        sheet.Cell(1, 9).Value = "Ping Gönder";

        for (int i = 0; i < Devices.Count; i++)
        {
            var d = Devices[i];
            int r = i + 2;
            sheet.Cell(r, 1).Value = d.No;
            sheet.Cell(r, 2).Value = d.Room;
            sheet.Cell(r, 3).Value = d.Class;
            sheet.Cell(r, 4).Value = d.DeviceSerial;
            sheet.Cell(r, 5).Value = d.OpsSerial;
            sheet.Cell(r, 6).Value = d.IP;
            sheet.Cell(r, 7).Value = d.MAC;
            sheet.Cell(r, 8).Value = d.PingDuration;
            sheet.Cell(r, 9).Value = d.PingStatus;
        }
        sheet.Row(1).Style.Font.Bold = true;
        sheet.Columns().AdjustToContents();
        workbook.SaveAs(dialog.FileName);
        StatusText.Text = "Excel kaydedildi";
    }

    private void LoadXlsx_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Excel dosyası (*.xlsx)|*.xlsx" };
        if (dialog.ShowDialog() != true) return;

        using var workbook = new XLWorkbook(dialog.FileName);
        var sheet = workbook.Worksheet(1);
        Devices.Clear();
        foreach (var row in sheet.RowsUsed().Skip(1))
        {
            Devices.Add(new DeviceRow
            {
                No = row.Cell(1).GetValue<int>(),
                Room = row.Cell(2).GetString(),
                Class = row.Cell(3).GetString(),
                DeviceSerial = row.Cell(4).GetString(),
                OpsSerial = row.Cell(5).GetString(),
                IP = row.Cell(6).GetString(),
                MAC = row.Cell(7).GetString(),
                PingDuration = row.Cell(8).GetString(),
                PingStatus = row.Cell(9).GetString()
            });
        }
        StatusText.Text = $"Yüklendi: {Devices.Count} cihaz";
        FooterText.Text = $"Toplam: {Devices.Count} cihaz";
    }
}
