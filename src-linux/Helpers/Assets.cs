using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System;

namespace Data_Package_Tool.Helpers
{
    public static class Assets
    {
        public static Bitmap Load(string fileName)
        {
            using var stream = AssetLoader.Open(new Uri($"avares://Data-Package-Tool-Linux/Assets/{fileName}"));
            return new Bitmap(stream);
        }

        public static Bitmap FileIcon { get; } = Load("FileIcon.png");
        public static Bitmap LoadingAnim { get; } = Load("LoadingAnim.gif");
    }
}
