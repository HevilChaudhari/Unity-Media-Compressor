using System.Collections;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hevul.MediaCompressor.Tests
{
    public class MediaCompressorEditModeTests
    {
        [Test]
        public void CompressionResult_ToString_WhenFailed_IncludesErrorMessage()
        {
            var result = new CompressionResult
            {
                Success = false,
                ErrorMessage = "No video track found"
            };

            StringAssert.Contains("Compression Failed: No video track found", result.ToString());
        }

        [Test]
        public void CompressionResult_ToString_WhenSucceeded_FormatsBytesAndSavings()
        {
            var result = new CompressionResult
            {
                Success = true,
                OutputPath = "/tmp/out.mp4",
                OriginalSizeBytes = 10 * 1024 * 1024,
                CompressedSizeBytes = 2 * 1024 * 1024,
                SavedPercentage = 80.0f,
                SavedToGallery = false
            };

            string text = result.ToString();
            StringAssert.Contains("10.00 MB", text);
            StringAssert.Contains("2.00 MB", text);
            StringAssert.Contains("-80.0%", text);
        }

        [Test]
        public void CacheDirectory_ExistsAndIsAccessible()
        {
            string dir = MediaCompressor.CacheDirectory;
            Assert.IsFalse(string.IsNullOrEmpty(dir));
            Assert.IsTrue(Directory.Exists(dir));
        }

        [Test]
        public void DeleteCompressedFile_RemovesExistingFileAndHandlesMissing()
        {
            string tempFile = Path.Combine(MediaCompressor.CacheDirectory, "test_delete_item.tmp");
            File.WriteAllText(tempFile, "dummy");
            Assert.IsTrue(File.Exists(tempFile));

            MediaCompressor.DeleteCompressedFile(tempFile);
            Assert.IsFalse(File.Exists(tempFile));

            // Should not throw for missing or null paths
            Assert.DoesNotThrow(() => MediaCompressor.DeleteCompressedFile(tempFile));
            Assert.DoesNotThrow(() => MediaCompressor.DeleteCompressedFile(null));
        }

        [Test]
        public void ClearCache_RemovesAllFilesInCacheDirectory()
        {
            string f1 = Path.Combine(MediaCompressor.CacheDirectory, "test_clear_1.tmp");
            string f2 = Path.Combine(MediaCompressor.CacheDirectory, "test_clear_2.tmp");
            File.WriteAllText(f1, "a");
            File.WriteAllText(f2, "b");

            MediaCompressor.ClearCache();

            Assert.IsFalse(File.Exists(f1));
            Assert.IsFalse(File.Exists(f2));
        }

        [UnityTest]
        public IEnumerator CompressImageAsync_NonExistentPath_ReturnsFailure()
        {
            Task<CompressionResult> task = MediaCompressor.CompressImageAsync("C:/nonexistent/missing_image.png");
            while (!task.IsCompleted) yield return null;

            Assert.IsFalse(task.Result.Success);
            StringAssert.Contains("does not exist", task.Result.ErrorMessage);
        }

        [UnityTest]
        public IEnumerator CompressVideoAsync_NonExistentPath_ReturnsFailure()
        {
            Task<CompressionResult> task = MediaCompressor.CompressVideoAsync("C:/nonexistent/missing_video.mp4");
            while (!task.IsCompleted) yield return null;

            Assert.IsFalse(task.Result.Success);
            StringAssert.Contains("does not exist", task.Result.ErrorMessage);
        }

        [UnityTest]
        public IEnumerator CompressImageAsync_ValidLargePng_CompressesToJpegInCache()
        {
            const int w = 2560;
            const int h = 1440;
            string srcPath = Path.Combine(Application.temporaryCachePath, "test_large_input.png");
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color32[] pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                byte g = (byte)(y * 255 / h);
                for (int x = 0; x < w; x++)
                {
                    byte r = (byte)(x * 255 / w);
                    byte b = (byte)(((x + y) * 127) / (w + h));
                    pixels[y * w + x] = new Color32(r, g, b, 255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(srcPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            Task<CompressionResult> task = MediaCompressor.CompressImageAsync(srcPath, saveToGallery: false, quality: 82, maxDimension: 1920);
            while (!task.IsCompleted) yield return null;

            CompressionResult res = task.Result;
            Assert.IsTrue(res.Success, res.ErrorMessage);
            Assert.IsTrue(File.Exists(res.OutputPath));
            StringAssert.EndsWith(".jpg", res.OutputPath);
            Assert.Greater(res.OriginalSizeBytes, 0);
            Assert.Greater(res.CompressedSizeBytes, 0);
            Assert.Less(res.CompressedSizeBytes, res.OriginalSizeBytes);

            if (File.Exists(srcPath)) File.Delete(srcPath);
            MediaCompressor.DeleteCompressedFile(res.OutputPath);
        }
    }
}
