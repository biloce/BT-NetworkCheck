using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace BTNetworkCheck;

public class DeviceRow : INotifyPropertyChanged
{
    private string _pingStatus = "Ping Gönder";
    private string _pingDuration = "None";
    private string _mac = "None";

    public int No { get; set; }
    public string Room { get; set; } = "";
    public string Class { get; set; } = "";
    public string DeviceSerial { get; set; } = "";
    public string OpsSerial { get; set; } = "";
    public string IP { get; set; } = "";

    public string MAC
    {
        get => _mac;
        set { _mac = value; OnPropertyChanged(); }
    }

    public string PingDuration
    {
        get => _pingDuration;
        set { _pingDuration = value; OnPropertyChanged(); }
    }

    public string PingStatus
    {
        get => _pingStatus;
        set { _pingStatus = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
