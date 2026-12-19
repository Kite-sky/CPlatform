using Platform.Model.Model;

namespace Platform.Client.Dtos
{
    internal class DeviceDto
    {
        public string Name { get; set; }
        public string IpAddress { get; set; }
        public ushort Port { get; set; }
        public DeviceTypes DeviceType { get; set; }
        public ProtocolTypes ProtocolType { get; set; }
        public string? Comments { get; set; }
    }
}