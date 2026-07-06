using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace M1CYBER_RaaS
{
    class Decryptor
    {
        private const string EXTENSION = ".M1CYBER";
        private const string KEY_FILE = @"C:\Windows\Temp\_key_M1CYBER.dat";
        private const string LOG_FILE = @"C:\Windows\Temp\_log_M1CYBER.json";

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        static void Main(string[] args)
        {
            Console.WriteLine("============================================================");
            Console.WriteLine("  M1CYBER RaaS - Decryptor");
            Console.WriteLine("  Restoration Tool - DIGISEC 2025");
            Console.WriteLine("============================================================");
            Console.WriteLine();

            try
            {
                if (!File.Exists(KEY_FILE))
                {
                    Console.WriteLine($"[!] Key file not found: {KEY_FILE}");
                    Console.WriteLine("[!] Cannot decrypt without the key.");
                    return;
                }

                byte[] key = LoadKey();
                Console.WriteLine("[+] Encryption key loaded");

                List<string> encryptedFiles = GetEncryptedFiles();
                
                if (encryptedFiles.Count == 0)
                {
                    Console.WriteLine("[*] No encrypted files found.");
                    CleanupRansomArtifacts();
                    return;
                }

                Console.WriteLine($"[*] Found {encryptedFiles.Count} encrypted files");
                Console.WriteLine("[*] Starting decryption...");

                int successCount = 0;
                int failCount = 0;

                foreach (string filepath in encryptedFiles)
                {
                    if (File.Exists(filepath))
                    {
                        if (DecryptFile(filepath, key))
                        {
                            successCount++;
                            Console.WriteLine($"  [+] Decrypted: {Path.GetFileName(filepath)}");
                        }
                        else
                        {
                            failCount++;
                        }
                    }
                }

                Console.WriteLine();
                Console.WriteLine($"[+] Decryption complete:");
                Console.WriteLine($"    Success: {successCount}");
                Console.WriteLine($"    Failed:  {failCount}");

                CleanupRansomArtifacts();

                if (File.Exists(KEY_FILE)) File.Delete(KEY_FILE);
                if (File.Exists(LOG_FILE)) File.Delete(LOG_FILE);

                Console.WriteLine();
                Console.WriteLine("[+] Ransom artifacts cleaned up");
                Console.WriteLine("[+] Wallpaper restored");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[!] Error: {ex.Message}");
            }
        }

        static byte[] LoadKey()
        {
            string encoded = File.ReadAllText(KEY_FILE).Trim();
            return Convert.FromBase64String(encoded);
        }

        static bool DecryptFile(string filepath, byte[] key)
        {
            try
            {
                byte[] data = File.ReadAllBytes(filepath);
                byte[] iv = new byte[16];
                byte[] ciphertext = new byte[data.Length - 16];

                Array.Copy(data, 0, iv, 0, 16);
                Array.Copy(data, 16, ciphertext, 0, ciphertext.Length);

                using (Aes aes = Aes.Create())
                {
                    aes.Key = key;
                    aes.IV = iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

                    using (MemoryStream ms = new MemoryStream())
                    {
                        using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Write))
                        {
                            cs.Write(ciphertext, 0, ciphertext.Length);
                            cs.FlushFinalBlock();
                        }

                        byte[] plaintext = ms.ToArray();
                        string originalPath = filepath.Substring(0, filepath.Length - EXTENSION.Length);
                        File.WriteAllBytes(originalPath, plaintext);
                    }
                }

                File.Delete(filepath);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [!] Error decrypting {filepath}: {ex.Message}");
                return false;
            }
        }

        static List<string> GetEncryptedFiles()
        {
            List<string> encryptedFiles = new List<string>();

            if (File.Exists(LOG_FILE))
            {
                try
                {
                    string logContent = File.ReadAllText(LOG_FILE);
                    // Simple JSON parsing - extract files array
                    int filesStart = logContent.IndexOf("\"files\": [");
                    if (filesStart >= 0)
                    {
                        int arrayStart = logContent.IndexOf('[', filesStart);
                        int arrayEnd = logContent.IndexOf(']', arrayStart);
                        string filesArray = logContent.Substring(arrayStart + 1, arrayEnd - arrayStart - 1);
                        
                        foreach (string file in filesArray.Split(new char[] { ',' }))
                        {
                            string cleanFile = file.Trim().Trim('"') + EXTENSION;
                            if (File.Exists(cleanFile))
                                encryptedFiles.Add(cleanFile);
                        }
                    }
                    
                    if (encryptedFiles.Count > 0)
                        return encryptedFiles;
                }
                catch { }
            }

            // Fallback: scan full user profile for encrypted files
            Console.WriteLine("[*] Scanning for .M1CYBER files...");
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string[] searchRoots = new string[]
            {
                Path.Combine(userProfile, "Desktop"),
                Path.Combine(userProfile, "Documents"),
                Path.Combine(userProfile, "Downloads"),
                Path.Combine(userProfile, "Pictures"),
                Path.Combine(userProfile, "Videos"),
                Path.Combine(userProfile, "Music"),
                Path.Combine(userProfile, "Favorites"),
                Path.Combine(userProfile, "OneDrive"),
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            };

            foreach (string rootDir in searchRoots)
            {
                if (!Directory.Exists(rootDir))
                    continue;

                try
                {
                    foreach (string filepath in Directory.GetFiles(rootDir, "*" + EXTENSION, SearchOption.AllDirectories))
                    {
                        encryptedFiles.Add(filepath);
                    }
                }
                catch { }
            }

            return encryptedFiles;
        }

        static void CleanupRansomArtifacts()
        {
            string[] artifacts = new string[]
            {
                @"C:\Windows\Temp\ransom_wallpaper.bmp",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "LISEZ_MOI.txt")
            };

            foreach (string artifact in artifacts)
            {
                if (File.Exists(artifact))
                {
                    try { File.Delete(artifact); }
                    catch { }
                }
            }

            try
            {
                string defaultWallpaper = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                    "Web", "Wallpaper", "Windows", "img0.jpg"
                );
                
                if (File.Exists(defaultWallpaper))
                {
                    SystemParametersInfo(0x0014, 0, defaultWallpaper, 0x01 | 0x02);
                }
            }
            catch { }
        }
    }
}
