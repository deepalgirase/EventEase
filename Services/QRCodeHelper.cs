using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using QRCoder;

namespace EventEase.Services
{
    public static class QRCodeHelper
    {
        public static byte[] GenerateQRCode(string text)
        {
            try
            {
                using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
                {
                    QRCodeData qrCodeData = qrGenerator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);

                    using (QRCode qrCode = new QRCode(qrCodeData))
                    {
                        using (Bitmap qrBitmap = qrCode.GetGraphic(20))
                        {
                            using (MemoryStream stream = new MemoryStream())
                            {
                                qrBitmap.Save(stream, ImageFormat.Png);
                                return stream.ToArray();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error generating QR code: {ex.Message}");
                return null;
            }
        }

        public static string GenerateQRCodeBase64(string text)
        {
            byte[] qrBytes = GenerateQRCode(text);
            if (qrBytes != null)
            {
                return Convert.ToBase64String(qrBytes);
            }
            return null;
        }
    }
}