using UnityEngine;
using UnityEditor;
using System.Diagnostics;
using System.IO;

namespace NaitikAndNitish.Editor
{
    public class KeystoreGenerator
    {
        [MenuItem("N and N/Build/🔐 Generate Release Keystore", priority = 20)]
        public static void GenerateKeystore()
        {
            string keystoreDir = "D:/Project/NaitikAndNitish/keystore";
            string keystorePath = Path.Combine(keystoreDir, "release.keystore");
            
            Directory.CreateDirectory(keystoreDir);
            
            if (File.Exists(keystorePath))
            {
                if (!EditorUtility.DisplayDialog("Keystore Exists", 
                    $"Keystore already exists at:\n{keystorePath}\n\nOverwrite?", "Yes", "No"))
                {
                    return;
                }
            }
            
            // Generate keystore using keytool
            string keytoolPath = GetKeytoolPath();
            if (string.IsNullOrEmpty(keytoolPath))
            {
                EditorUtility.DisplayDialog("Error", "keytool not found. Install Java JDK.", "OK");
                return;
            }
            
            string alias = "nandn";
            string storePass = GenerateSecurePassword(16);
            string keyPass = GenerateSecurePassword(16);
            string dname = "CN=N and N, OU=Games, O=NandN, L=City, ST=State, C=IN";
            
            string args = $"-genkeypair -v " +
                         $"-keystore \"{keystorePath}\" " +
                         $"-alias {alias} " +
                         $"-keyalg RSA " +
                         $"-keysize 2048 " +
                         $"-validity 10000 " +
                         $"-storepass {storePass} " +
                         $"-keypass {keyPass} " +
                         $"-dname \"{dname}\"";
            
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = keytoolPath,
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            
            try
            {
                using (Process process = Process.Start(psi))
                {
                    process.WaitForExit();
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    
                    if (process.ExitCode == 0)
                    {
                        // Save passwords securely (in real project, use secure storage)
                        string credPath = Path.Combine(keystoreDir, "credentials.txt");
                        File.WriteAllText(credPath, $"Keystore: {keystorePath}\nAlias: {alias}\nStore Password: {storePass}\nKey Password: {keyPass}\n\n⚠️ KEEP THIS FILE SAFE! ⚠️");
                        
                        EditorUtility.DisplayDialog("Success!", 
                            $"Keystore generated!\n\nPath: {keystorePath}\nAlias: {alias}\nStore Password: {storePass}\nKey Password: {keyPass}\n\nCredentials saved to: {credPath}\n\n⚠️ BACKUP THESE CREDENTIALS! ⚠️", "OK");
                    }
                    else
                    {
                        EditorUtility.DisplayDialog("Error", $"Failed to generate keystore:\n{error}", "OK");
                    }
                }
            }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Error", $"Exception: {e.Message}", "OK");
            }
        }
        
        private static string GetKeytoolPath()
        {
            // Try common locations
            string[] possiblePaths = {
                @"C:\Program Files\Java\jdk-17\bin\keytool.exe",
                @"C:\Program Files\Java\jdk-11\bin\keytool.exe",
                @"C:\Program Files\Unity\Hub\Editor\2022.3.0f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe",
                @"C:\Program Files\Unity\Hub\Editor\2022.3.0f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\jre\bin\keytool.exe"
            };
            
            foreach (var path in possiblePaths)
            {
                if (File.Exists(path)) return path;
            }
            
            // Try from JAVA_HOME
            string javaHome = System.Environment.GetEnvironmentVariable("JAVA_HOME");
            if (!string.IsNullOrEmpty(javaHome))
            {
                string path = Path.Combine(javaHome, "bin", "keytool.exe");
                if (File.Exists(path)) return path;
            }
            
            return null;
        }
        
        private static string GenerateSecurePassword(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!@#$%^&*";
            var random = new System.Security.Cryptography.RNGCryptoServiceProvider();
            byte[] bytes = new byte[length];
            random.GetBytes(bytes);
            
            char[] result = new char[length];
            for (int i = 0; i < length; i++)
            {
                result[i] = chars[bytes[i] % chars.Length];
            }
            return new string(result);
        }
    }
}