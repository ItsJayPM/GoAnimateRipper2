using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GoAnimateRipper2.Managers
{
    //I HATE XML API I HATE XML API I HATE XML API
    internal class ConfigManager
    {
        String dom = "https://type.your.asset/path/here";
        String dir = "C:\\Type\\Your\\Asset\\Path\\Here";
        String file = $".\\r2cfg.txt";
        private static ConfigManager instance;

        public ConfigManager()
        {
            if (File.Exists(file))
            {
                String[] d = File.ReadAllLines(file);
                try
                {
                    dom = d[0];
                    dir = d[1];
                }
                catch
                {
                    Console.WriteLine("[ConfigManager.cs] Bad config...");
                    dom = "https://type.your.asset/path/here";
                    dir = "C:\\Type\\Your\\Asset\\Path\\Here";
                }
            }
            writeCfg();
            instance = this;
        }

        public static ConfigManager getInstance()
        {
            return instance;
        }

        public String getDomain()
        {
            return dom;
        }

        public void setDomain(String dom)
        {
            this.dom = dom;
            writeCfg();
        }

        public String getDirectory()
        {
            return dir;
        }

        public void setDirectory(String dir)
        {
            this.dir = dir;
            writeCfg();
        }

        public void writeCfg()
        {
            String[] dat = {dom, dir};
            File.WriteAllLines(file, dat);
        }
    }
}
