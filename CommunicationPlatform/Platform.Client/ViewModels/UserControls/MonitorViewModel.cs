using PropertyChanged;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Platform.Client.ViewModels.UserControls
{
    public enum SignalLevel
    {
        Normal,
        Warning,
        Alarm,
    }

    /// <summary>
    /// 实时监控（演示）：用定时器模拟设备信号，无真实采集链路。
    /// 后续接入采集服务时，把 OnTick 换成服务推送即可。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class MonitorViewModel : BindableBase, IDisposable
    {
        private const double ChartWidth = 640;
        private const double ChartHeight = 160;
        private const int HistoryCount = 60;
        private const double TemperatureMin = 10;
        private const double TemperatureMax = 50;

        private readonly DispatcherTimer _timer;
        private readonly Random _random = new();
        private readonly List<double> _temperatureHistory = new();
        private double _phase;
        private bool _userPaused;
        private bool _disposed;

        public ObservableCollection<MonitorSignal> Signals { get; } = new();
        public ObservableCollection<MonitorDevice> Devices { get; } = new();

        public string SignalCountText => Signals.Count.ToString();

        public int AlarmCount { get; private set; }

        [DependsOn(nameof(AlarmCount))]
        public string AlarmText => AlarmCount.ToString();

        public long SampleCount { get; private set; } = 1284560;

        [DependsOn(nameof(SampleCount))]
        public string SampleCountText => SampleCount.ToString("N0");

        public string OnlineText => $"{Devices.Count(d => d.IsOnline)}/{Devices.Count}";

        public string LastUpdateText { get; private set; } = "--:--:--";

        public string TemperatureText { get; private set; } = "--";
        public string TemperatureTrendIcon { get; private set; } = "MinusThin";
        public string TemperatureTrendColor { get; private set; } = "#9E9E9E";

        public bool IsRunning { get; private set; }

        [DependsOn(nameof(IsRunning))]
        public string RunStateText => IsRunning ? "采集中" : "已暂停";

        [DependsOn(nameof(IsRunning))]
        public string RunBadgeBackground => IsRunning ? "#E8F5E9" : "#EEEEEE";

        [DependsOn(nameof(IsRunning))]
        public string RunBadgeForeground => IsRunning ? "#2E7D32" : "#757575";

        [DependsOn(nameof(IsRunning))]
        public string RunBadgeDot => IsRunning ? "#4CAF50" : "#9E9E9E";

        [DependsOn(nameof(IsRunning))]
        public string ToggleText => IsRunning ? "暂停采集" : "继续采集";

        [DependsOn(nameof(IsRunning))]
        public string ToggleIcon => IsRunning ? "Pause" : "Play";

        public PointCollection ChartPoints { get; private set; } = new();
        public PointCollection ChartFillPoints { get; private set; } = new();

        public DelegateCommand ToggleCommand { get; }

        public MonitorViewModel()
        {
            SeedData();
            UpdateChart(Signals[0].Value);

            ToggleCommand = new DelegateCommand(Toggle);
            _timer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromSeconds(1),
            };
            _timer.Tick += OnTick;

            // 首屏先刷新一次，避免出现 “--” 占位
            OnTick(null, EventArgs.Empty);
        }

        public void Start()
        {
            if (_disposed || _userPaused) return;
            if (!_timer.IsEnabled) _timer.Start();
            IsRunning = true;
        }

        public void Stop()
        {
            _timer.Stop();
            IsRunning = false;
        }

        private void Toggle()
        {
            if (IsRunning)
            {
                _userPaused = true;
                Stop();
            }
            else
            {
                _userPaused = false;
                Start();
            }
        }

        private void OnTick(object? sender, EventArgs e)
        {
            _phase += 0.16;

            foreach (var signal in Signals)
            {
                var wave = Math.Sin(_phase + signal.Phase) * signal.Step * 0.8;
                var noise = (_random.NextDouble() - 0.5) * signal.Step * 0.6;
                var next = Math.Clamp(signal.Value + wave + noise, signal.RangeLow, signal.RangeHigh);

                signal.Trend = next > signal.Value + signal.Step * 0.05 ? 1
                    : next < signal.Value - signal.Step * 0.05 ? -1
                    : 0;
                signal.Value = next;
            }

            foreach (var device in Devices.Where(d => d.IsOnline))
                device.Latency = Math.Clamp(device.Latency + _random.Next(-3, 4), 8, 120);

            AlarmCount = Signals.Count(s => s.Level == SignalLevel.Alarm);
            SampleCount += Signals.Count;
            LastUpdateText = DateTime.Now.ToString("HH:mm:ss");

            UpdateChart(Signals[0].Value);
        }

        private void UpdateChart(double temperature)
        {
            _temperatureHistory.Add(temperature);
            while (_temperatureHistory.Count > HistoryCount) _temperatureHistory.RemoveAt(0);

            var points = new PointCollection(HistoryCount);
            var offset = HistoryCount - _temperatureHistory.Count;
            for (var i = 0; i < HistoryCount; i++)
            {
                var value = i < offset ? _temperatureHistory[0] : _temperatureHistory[i - offset];
                var x = ChartWidth * i / (HistoryCount - 1);
                var y = ChartHeight
                    - (Math.Clamp(value, TemperatureMin, TemperatureMax) - TemperatureMin)
                    / (TemperatureMax - TemperatureMin) * ChartHeight;
                points.Add(new Point(x, y));
            }

            ChartPoints = points;
            ChartFillPoints = new PointCollection(points)
            {
                new Point(ChartWidth, ChartHeight),
                new Point(0, ChartHeight),
            };

            TemperatureText = $"{temperature:F1} ℃";

            var previous = _temperatureHistory.Count > 1 ? _temperatureHistory[^2] : temperature;
            var delta = temperature - previous;
            TemperatureTrendIcon = delta > 0.05 ? "ArrowUpThin" : delta < -0.05 ? "ArrowDownThin" : "MinusThin";
            TemperatureTrendColor = delta > 0.05 ? "#EF6C00" : delta < -0.05 ? "#00897B" : "#9E9E9E";
        }

        private void SeedData()
        {
            Signals.Add(new MonitorSignal
            {
                Key = "temperature", Name = "入口温度", Unit = "℃", Icon = "Thermometer", Decimals = 1,
                Low = 20, High = 40, RangeLow = 0, RangeHigh = 60, Step = 0.9, Value = 31.8,
            });
            Signals.Add(new MonitorSignal
            {
                Key = "pressure", Name = "管道压力", Unit = "MPa", Icon = "Gauge", Decimals = 2,
                Low = 0.4, High = 0.9, RangeLow = 0, RangeHigh = 1.2, Step = 0.03, Value = 0.62, Phase = 1.7,
            });
            Signals.Add(new MonitorSignal
            {
                Key = "flow", Name = "瞬时流量", Unit = "m³/h", Icon = "ChartLine", Decimals = 1,
                Low = 10, High = 30, RangeLow = 0, RangeHigh = 40, Step = 0.8, Value = 21.4, Phase = 3.1,
            });
            Signals.Add(new MonitorSignal
            {
                Key = "level", Name = "罐体液位", Unit = "m", Icon = "Water", Decimals = 2,
                Low = 1.5, High = 4.2, RangeLow = 0, RangeHigh = 5, Step = 0.05, Value = 2.85, Phase = 4.4,
            });
            Signals.Add(new MonitorSignal
            {
                Key = "speed", Name = "电机转速", Unit = "r/min", Icon = "Speedometer", Decimals = 0,
                Low = 1400, High = 1600, RangeLow = 1200, RangeHigh = 1800, Step = 10, Value = 1480, Phase = 0.9,
            });
            Signals.Add(new MonitorSignal
            {
                Key = "current", Name = "运行电流", Unit = "A", Icon = "Flash", Decimals = 2,
                Low = 5, High = 11, RangeLow = 4, RangeHigh = 13, Step = 0.15, Value = 8.4, Phase = 2.5,
            });

            // 预填一段温度历史，让趋势图首屏就有形状
            for (var i = 0; i < HistoryCount; i++)
                _temperatureHistory.Add(31.8 + Math.Sin(i / 7.0) * 2.2);

            Devices.Add(new MonitorDevice { Name = "1#加热炉", Address = "192.168.1.11", Protocol = "ModbusTcp", IsOnline = true, Latency = 32 });
            Devices.Add(new MonitorDevice { Name = "2#反应釜", Address = "192.168.1.12", Protocol = "S7", IsOnline = true, Latency = 41 });
            Devices.Add(new MonitorDevice { Name = "进口泵", Address = "192.168.1.21", Protocol = "ModbusRtu", IsOnline = true, Latency = 18 });
            Devices.Add(new MonitorDevice { Name = "出口泵", Address = "192.168.1.22", Protocol = "ModbusRtu", IsOnline = true, Latency = 22 });
            Devices.Add(new MonitorDevice { Name = "储罐液位", Address = "192.168.1.31", Protocol = "Mqtt", IsOnline = true, Latency = 65 });
            Devices.Add(new MonitorDevice { Name = "流量计", Address = "192.168.1.32", Protocol = "Tcp", IsOnline = false, Latency = 0 });
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _timer.Stop();
            _timer.Tick -= OnTick;
        }
    }

    /// <summary>模拟信号点位：当前值、正常范围、趋势</summary>
    [AddINotifyPropertyChangedInterface]
    public class MonitorSignal
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public int Decimals { get; set; }

        /// <summary>正常范围下限 / 上限，越界即报警</summary>
        public double Low { get; set; }

        public double High { get; set; }

        /// <summary>物理量程，用于模拟随机游走的边界</summary>
        public double RangeLow { get; set; }

        public double RangeHigh { get; set; }

        /// <summary>单步波动幅度</summary>
        public double Step { get; set; }

        /// <summary>正弦相位，让各信号曲线错开</summary>
        public double Phase { get; set; }

        public double Value { get; set; }

        /// <summary>1 上升，-1 下降，0 持平</summary>
        public int Trend { get; set; }

        [DependsOn(nameof(Value), nameof(Decimals), nameof(Unit))]
        public string ValueText => $"{Value.ToString("F" + Decimals)} {Unit}";

        public string RangeText => $"正常 {Low:0.##} ~ {High:0.##} {Unit}";

        [DependsOn(nameof(Value))]
        public SignalLevel Level
        {
            get
            {
                if (Value < Low || Value > High) return SignalLevel.Alarm;
                var span = High - Low;
                return Value - Low < span * 0.12 || High - Value < span * 0.12
                    ? SignalLevel.Warning
                    : SignalLevel.Normal;
            }
        }

        [DependsOn(nameof(Level))]
        public string Status => Level switch
        {
            SignalLevel.Alarm => "报警",
            SignalLevel.Warning => "预警",
            _ => "正常",
        };

        [DependsOn(nameof(Level))]
        public string StatusColor => Level switch
        {
            SignalLevel.Alarm => "#C62828",
            SignalLevel.Warning => "#EF6C00",
            _ => "#2E7D32",
        };

        [DependsOn(nameof(Level))]
        public string StatusBackground => Level switch
        {
            SignalLevel.Alarm => "#FFEBEE",
            SignalLevel.Warning => "#FFF3E0",
            _ => "#E8F5E9",
        };

        [DependsOn(nameof(Trend))]
        public string TrendIcon => Trend > 0 ? "ArrowUpThin" : Trend < 0 ? "ArrowDownThin" : "MinusThin";

        [DependsOn(nameof(Trend))]
        public string TrendColor => Trend > 0 ? "#EF6C00" : Trend < 0 ? "#00897B" : "#9E9E9E";
    }

    /// <summary>模拟设备在线状态</summary>
    [AddINotifyPropertyChangedInterface]
    public class MonitorDevice
    {
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Protocol { get; set; } = string.Empty;
        public bool IsOnline { get; set; }
        public int Latency { get; set; }

        [DependsOn(nameof(IsOnline))]
        public string StatusText => IsOnline ? "在线" : "离线";

        [DependsOn(nameof(IsOnline))]
        public string StatusColor => IsOnline ? "#2E7D32" : "#9E9E9E";

        [DependsOn(nameof(IsOnline), nameof(Latency))]
        public string LatencyText => IsOnline ? $"{Latency} ms" : "--";

        public string ProtocolText => $"{Protocol} · {Address}";
    }
}
