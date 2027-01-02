using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Security.Policy;

namespace GoAnimateRipper2
{
    public class AssetManager
    {
        MainControl mainControl = MainControl.getInstance();
        HttpClient httpClient = new HttpClient();

        private readonly String[] VALID_MIMES =
        {
            ".swf",
            ".png",
            ".jpg",
            ".jpeg",
            ".xml",
            ".mp3",
            ".wav"
        };

        List<string> pathes = new List<string>();
        Boolean autoMode = false;
        byte[] key;

        Boolean localMode = false;

        public AssetManager()
        {
            //Set user agent to help with FT security gate
            httpClient.DefaultRequestHeaders.Add("User-Agent", "GoAnimateRipper2");

            autoMode = mainControl.decryptionKey != "(auto)" ? false : true;
            localMode = mainControl.localMode;
            key = Encoding.ASCII.GetBytes(mainControl.decryptionKey);
        }

        /// <summary>
        /// Task <c>DownloadAssetDirect</c> downloads the asset with direct addressing.
        /// </summary>
        /// (<paramref name="url"/>,<paramref name="path"/>)
        /// <param name="url">The url the asset is located.</param>
        /// <param name="path">The path where it needs to be downloaded.</param>
        public async Task<bool> DownloadAssetDirect(string url, string path)
        {
            using (var response = await httpClient.GetAsync(url))
            {
                if (!(response.StatusCode == System.Net.HttpStatusCode.Found || response.StatusCode == System.Net.HttpStatusCode.OK))
                {
                    mainControl.writeMessage($"[ERROR] Server returned {response.StatusCode} at {url}...");
                    return false;
                }
                var data = await response.Content.ReadAsByteArrayAsync();
                File.WriteAllBytes(path, data);
                return true;
            }
        }

        /// <summary>
        /// Task <c>DownloadAsset</c> downloads the asset, and if applicable, decrypts, re-encrypts, and sets up for decompiling.
        /// </summary>
        /// (<paramref name="path"/>,<paramref name="isSupposedToHaveEncryption"/>)
        /// <param name="path">The path fragment. The function handles the local and download with the fragment.</param>
        /// <param name="isSupposedToHaveEncryption">If the file is SUPPOSED to have encryption; Only applicable to SWFs.</param>
        public async Task<bool> DownloadAsset(string path, bool isSupposedToHaveEncryption)
        {
            //bug fix for yme
            if (!path.Contains(".")) path += ".swf";

            Debug.Assert(VALID_MIMES.Contains(path.Substring(path.LastIndexOf(".")).ToLower()), "[Managers/AssetManager.cs > DownloadAsset()] unexpected file type.");
            //Setup Phase.s

            bool isSwf = true;
            if (!path.ToLower().EndsWith(".swf"))
            {
                isSwf = false;
            }

            bool isXml = true;
            if (!path.ToLower().EndsWith(".xml"))
            {
                isXml = false;
            }

            if (!mainControl.doDecompile && File.Exists(GetLocalPath(path)) && !mainControl.overwriteFiles)
            {
                return false;
            }

            if ((isSwf && mainControl.skipFlash) || (!isSwf && !isXml && mainControl.skipNonFlash))
            {
                return false;
            }
            Byte[] data = { };
            //Execution Phase.
            if (localMode)
            {
                try
                {
                    data = File.ReadAllBytes(GetPathAsUrl(path));
                }
                catch
                {
                    return false;
                }
            }
            else
            {
                    var response = await httpClient.GetAsync(GetPathAsUrl(path));
                    Console.WriteLine(httpClient.DefaultRequestHeaders);
                    Console.WriteLine(response.Headers);
                    if (!(response.StatusCode == System.Net.HttpStatusCode.Found || response.StatusCode == System.Net.HttpStatusCode.OK))
                    {
                        mainControl.writeMessage($"[ERROR] Server returned {response.StatusCode} at {GetPathAsUrl(path)}...", true);
                        //Hack to make sure it doesn't crash when requesting invalid xml urls.
                        if (!path.ToLower().Contains(".xml")) return false;
                    }
                    data = await response.Content.ReadAsByteArrayAsync();
            }
            bool keySuccessfullyMatched = true;
            bool isFileEncrypted = !EncryptionManager.IsFlashPrefix(data);
            // If it's a SWF, deal with encryption jargon.
            if (isSwf)
            {

                // If auto mode, try and figure out the key.
                if (isSupposedToHaveEncryption && autoMode)
                {
                    key = EncryptionManager.DetermineKey(data);
                    if (key == null) keySuccessfullyMatched = false;
                }
                // If the key was found, decrypt. If it isn't auto mode, it will always work.
                if (isSupposedToHaveEncryption && mainControl.doDecryption && keySuccessfullyMatched)
                {
                    data = EncryptionManager.Decrypt(key, data);
                }
                // If re-encrypt is checked and everything succeeded (or a specific edge case occured where auto mode was on and the file was supposed to be encrypted but wasn't), do re-encryption.
                if (mainControl.doReEncryption && isSupposedToHaveEncryption && (keySuccessfullyMatched || !isFileEncrypted))
                {
                    data = EncryptionManager.Decrypt(Encoding.ASCII.GetBytes(mainControl.reEncryptionKey), data);
                }
            }

            //Output phase.
            //If we're in FFDec mode, save the path for later, and place the file in the JPEXS target folder.
            if (mainControl.doDecompile && isSwf)
            {
                if (pathes.Contains(GetLocalPath(path))) return false; //Dupes CANNOT exist. It's kindof a whatev thing normally but in this context we need to make sure.
                String dir = $".\\\\ffdec_working";
                Directory.CreateDirectory(dir);
                pathes.Add(GetLocalPath(path));
                dir = $".\\\\ffdec_working\\" + (pathes.Count - 1) + ".swf";
                File.WriteAllBytes(dir, data);

            }
            else
            {
                File.WriteAllBytes(GetLocalPath(path), data);
            }

            return true;
        }

        /// <summary>
        /// void <c>GetPathAsUrl</c> returns path as full URL path.
        /// </summary>
        private String GetPathAsUrl(string path)
        {
            if (localMode)
            {
                return mainControl.domain + path;
            }    
            return mainControl.domain + path.Replace("\\", "/");
        }

        /// <summary>
        /// void <c>GetLocalPath</c> returns path as full directory path.
        /// </summary>
        public String GetLocalPath(string path)
        {
            Directory.CreateDirectory(path.Substring(0, path.LastIndexOf("\\")));
            return ".\\" + path;
        }

        public List<string> getPathes()
        {
            return pathes;
        }
    }
}
