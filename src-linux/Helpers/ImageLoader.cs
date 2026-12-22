using Avalonia.Media.Imaging;
using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace Data_Package_Tool.Helpers
{
    public static class ImageLoader
    {
        private static readonly HttpClient client = new HttpClient();

        public static async Task<Bitmap> LoadAsync(string url)
        {
            var bytes = await client.GetByteArrayAsync(url);
            using var stream = new MemoryStream(bytes);
            return new Bitmap(stream);
        }
    }
}
