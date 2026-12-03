using System.Text;
using QRCoder;

namespace Vispl_Kapson.UI.Components.Storefront.Shared;

public static class QrCodeSvgHelper
{
    public static string ToDataUri(string payload, int pixelsPerModule = 6)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        var svg = new SvgQRCode(data).GetGraphic(
            pixelsPerModule,
            darkColorHex: "#111827",
            lightColorHex: "#FFFFFF",
            drawQuietZones: true);
        var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
        return $"data:image/svg+xml;base64,{base64}";
    }

    public static string FormatMegabytes(long bytes) =>
        bytes <= 0 ? "0 MB" : $"{bytes / (1024d * 1024d):0.0} MB";
}
