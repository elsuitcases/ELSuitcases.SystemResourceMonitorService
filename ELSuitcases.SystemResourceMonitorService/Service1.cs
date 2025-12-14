using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using Microsoft.VisualBasic.Devices;

namespace ELSuitcases.SystemResourceMonitorService
{
    public partial class Service1 : ServiceBase
    {
        private const string CONFIG_KEY_NAME_UPDATE_INTERVAL = "UPDATE_INTERVAL_SEC";
        private const int DEFAULT_UPDATE_INTERVAL_SEC = 30;

        private TimeSpan intervalUpdate = TimeSpan.FromSeconds(DEFAULT_UPDATE_INTERVAL_SEC);
        private System.Timers.Timer timerUsage;
        private ComputerInfo ciInfo;
        private PerformanceCounter pcCpu;

        public CounterInfoRecord SystemCounterInfo
        {
            get; set;
        }



        public Service1()
        {
            InitializeComponent();

            SystemCounterInfo = new CounterInfoRecord();
        }



        protected override void OnStart(string[] args)
        {
            LoadAppConfig();
            Initialize(intervalUpdate);
            timerUsage.Start();
        }

        protected override void OnStop()
        {
            if (timerUsage != null)
            {
                timerUsage.Stop();
                timerUsage.Dispose();
                timerUsage = null;
            }
            if (pcCpu != null)
            {
                pcCpu.Close();
                pcCpu.Dispose();
                pcCpu = null;
            }
            if (ciInfo != null)
            {
                ciInfo = null;
            }
        }

        private void TimerUsage_Elapsed(object sender, ElapsedEventArgs e)
        {
            SystemCounterInfo.CpuUsage = GetCpuUsage();
            SystemCounterInfo.CpuUsageTime = DateTime.Now;
            if (SystemCounterInfo.CpuUsageMin == 0)
            {
                SystemCounterInfo.CpuUsageMin = SystemCounterInfo.CpuUsage;
                SystemCounterInfo.CpuUsageMinTime = SystemCounterInfo.CpuUsageTime;
            }
            if ((SystemCounterInfo.CpuUsage > 0) &&
                (SystemCounterInfo.CpuUsage <= SystemCounterInfo.CpuUsageMin))
            {
                SystemCounterInfo.CpuUsageMin = SystemCounterInfo.CpuUsage;
                SystemCounterInfo.CpuUsageMinTime = SystemCounterInfo.CpuUsageTime;
            }
            if (SystemCounterInfo.CpuUsage >= SystemCounterInfo.CpuUsageMax)
            {
                SystemCounterInfo.CpuUsageMax = SystemCounterInfo.CpuUsage;
                SystemCounterInfo.CpuUsageMaxTime = SystemCounterInfo.CpuUsageTime;
            }

            SystemCounterInfo.RamUsage = GetRamUsage();
            SystemCounterInfo.RamUsageTime = DateTime.Now;
            if (SystemCounterInfo.RamUsage <= SystemCounterInfo.RamUsageMin)
            {
                SystemCounterInfo.RamUsageMin = SystemCounterInfo.RamUsage;
                SystemCounterInfo.RamUsageMinTime = SystemCounterInfo.RamUsageTime;
            }
            if (SystemCounterInfo.RamUsage >= SystemCounterInfo.RamUsageMax)
            {
                SystemCounterInfo.RamUsageMax = SystemCounterInfo.RamUsage;
                SystemCounterInfo.RamUsageMaxTime = SystemCounterInfo.RamUsageTime;
            }

            SystemCounterInfo.GpuUsage = GetGpuUsage();
            SystemCounterInfo.GpuUsageTime = DateTime.Now;
            if (SystemCounterInfo.GpuUsageMin == 0)
            {
                SystemCounterInfo.GpuUsageMin = SystemCounterInfo.GpuUsage;
                SystemCounterInfo.GpuUsageMinTime = SystemCounterInfo.GpuUsageTime;
            }
            if ((SystemCounterInfo.GpuUsage > 0) &&
                (SystemCounterInfo.GpuUsage <= SystemCounterInfo.GpuUsageMin))
            {
                SystemCounterInfo.GpuUsageMin = SystemCounterInfo.GpuUsage;
                SystemCounterInfo.GpuUsageMinTime = SystemCounterInfo.GpuUsageTime;
            }
            if (SystemCounterInfo.GpuUsage >= SystemCounterInfo.GpuUsageMax)
            {
                SystemCounterInfo.GpuUsageMax = SystemCounterInfo.GpuUsage;
                SystemCounterInfo.GpuUsageMaxTime = SystemCounterInfo.GpuUsageTime;
            }

            SystemCounterInfo.HddCUsage = GetHddCUsage();
            SystemCounterInfo.HddCUsageTime = DateTime.Now;
            if (SystemCounterInfo.HddCUsage < SystemCounterInfo.HddCUsageMin)
            {
                SystemCounterInfo.HddCUsageMin = SystemCounterInfo.HddCUsage;
                SystemCounterInfo.HddCUsageMinTime = SystemCounterInfo.HddCUsageTime;
            }
            if (SystemCounterInfo.HddCUsage > SystemCounterInfo.HddCUsageMax)
            {
                SystemCounterInfo.HddCUsageMax = SystemCounterInfo.HddCUsage;
                SystemCounterInfo.HddCUsageMaxTime = SystemCounterInfo.HddCUsageTime;
            }

            // TO-DO : Update data
        }



        private void Initialize(TimeSpan interval)
        {
            pcCpu = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            pcCpu.NextValue();
            ciInfo = new ComputerInfo();

            Thread.Sleep(500);

            SystemCounterInfo.CpuUsage = GetCpuUsage();
            SystemCounterInfo.CpuUsageTime = DateTime.Now;
            SystemCounterInfo.CpuUsageMin = SystemCounterInfo.CpuUsage;
            SystemCounterInfo.CpuUsageMinTime = SystemCounterInfo.CpuUsageTime;

            SystemCounterInfo.RamUsage = GetRamUsage();
            SystemCounterInfo.RamUsageTime = DateTime.Now;
            SystemCounterInfo.RamUsageMin = SystemCounterInfo.RamUsage;
            SystemCounterInfo.RamUsageMinTime = SystemCounterInfo.RamUsageTime;

            SystemCounterInfo.GpuUsage = GetGpuUsage();
            SystemCounterInfo.GpuUsageTime = DateTime.Now;
            SystemCounterInfo.GpuUsageMin = SystemCounterInfo.GpuUsage;
            SystemCounterInfo.GpuUsageMinTime = SystemCounterInfo.GpuUsageTime;

            SystemCounterInfo.HddCUsage = GetHddCUsage();
            SystemCounterInfo.HddCUsageTime = DateTime.Now;
            SystemCounterInfo.HddCUsageMin = SystemCounterInfo.HddCUsage;
            SystemCounterInfo.HddCUsageMinTime = SystemCounterInfo.HddCUsageTime;

            if (timerUsage != null)
            {
                timerUsage.Stop();
                timerUsage.Dispose();
                timerUsage = null;
            }
            timerUsage = new System.Timers.Timer()
            {
                Interval = intervalUpdate.TotalMilliseconds
            };
            timerUsage.Elapsed += TimerUsage_Elapsed;
        }

        private float GetCpuUsage()
        {
            if (pcCpu == null)
                return 0;
            else
                return pcCpu.NextValue();
        }

        private float GetRamUsage()
        {
            if (ciInfo == null)
                return 0;
            else
                return (((float)ciInfo.TotalPhysicalMemory - (float)ciInfo.AvailablePhysicalMemory) / (float)ciInfo.TotalPhysicalMemory) * 100;
        }

        private float GetGpuUsage()
        {
            float gpuUsage = 0;

            List<PerformanceCounter> lstPcGpu = new PerformanceCounterCategory("GPU Engine")
                                                    .GetInstanceNames()
                                                    .Where(name => name.EndsWith("engtype_3D"))
                                                    .Select(name => new PerformanceCounter("GPU Engine", "Utilization Percentage", name))
                                                    .ToList();

            if ((lstPcGpu != null) && (lstPcGpu.Count > 0))
            {
                try
                {
                    lstPcGpu.ForEach(c => c.NextValue());
                }
                catch (InvalidOperationException) { }
                catch (ArgumentNullException) { }
                catch (Exception) { }

                Thread.Sleep(500);

                try
                {
                    gpuUsage = lstPcGpu.Sum(c => c.NextValue());
                }
                catch (InvalidOperationException) { }
                catch (ArgumentNullException) { }
                catch (Exception) { }

                foreach (var pc in lstPcGpu)
                {
                    pc.Dispose();
                }
            }

            return gpuUsage;
        }

        private float GetHddCUsage()
        {
            return GetDriveUsage("C");
        }

        private float GetDriveUsage(string driveLetter)
        {
            float driveUsage = 0;

            DriveInfo di = DriveInfo.GetDrives()
                                .Where(d => d.Name == string.Format("{0}:\\", driveLetter.ToUpper()))
                                .SingleOrDefault();
            if (di != null)
                driveUsage = ((float)(di.TotalSize - di.TotalFreeSpace) / di.TotalSize) * 100;

            return driveUsage;
        }

        private float GetAllGpuMemoryUsage()
        {
            return ((float)GetAllGpuMemoryUsedSize() / (float)GetAllGpuMemoryTotalSize()) * 100;
        }

        private ulong GetAllGpuMemoryTotalSize()
        {
            ulong gpuRamTotal = 0;

            var searcher = new ManagementObjectSearcher("SELECT Name, AdapterRAM FROM Win32_VideoController");

            foreach (ManagementObject obj in searcher.Get())
            {
                ulong ramBytes = ulong.Parse(obj["AdapterRAM"].ToString());
                gpuRamTotal += ramBytes;
            }

            return gpuRamTotal;
        }

        private ulong GetAllGpuMemoryUsedSize()
        {
            ulong gpuRamUsed = 0;

            PerformanceCounterCategory category = new PerformanceCounterCategory("GPU Adapter Memory");
            List<PerformanceCounter> lstPcGpu = category.GetInstanceNames()
                                                        .SelectMany(instance => category.GetCounters(instance))
                                                        .Where(counter => counter.CounterName == "Dedicated Usage")
                                                        .ToList();

            if ((lstPcGpu != null) && (lstPcGpu.Count > 0))
            {
                try
                {
                    gpuRamUsed = (ulong)lstPcGpu.Sum(counter => counter.NextValue());
                }
                catch (InvalidOperationException) { }
                catch (ArgumentNullException) { }
                catch (Exception) { }

                foreach (var pc in lstPcGpu)
                {
                    pc.Dispose();
                }
            }

            return gpuRamUsed;
        }

        private string GetSystemHostName()
        {
            return Dns.GetHostName();
        }

        private string GetSystemIPAddress()
        {
            string ip = "";

            using (var client = new WebClient())
                ip = client.DownloadString("https://api.ipify.org");

            return ip;
        }

        private void LoadAppConfig()
        {
            if (ConfigurationManager.AppSettings[CONFIG_KEY_NAME_UPDATE_INTERVAL] == null)
            {
                intervalUpdate = TimeSpan.FromSeconds(1);
            }
            else
            {
                intervalUpdate = TimeSpan.FromSeconds(int.Parse(ConfigurationManager.AppSettings[CONFIG_KEY_NAME_UPDATE_INTERVAL]));
            }
        }

        private void SaveAppConfig()
        {
            Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);

            // 업데이트 주기
            if (config.AppSettings.Settings[CONFIG_KEY_NAME_UPDATE_INTERVAL] != null)
                config.AppSettings.Settings[CONFIG_KEY_NAME_UPDATE_INTERVAL].Value = intervalUpdate.Seconds.ToString();
            else
                config.AppSettings.Settings.Add(CONFIG_KEY_NAME_UPDATE_INTERVAL, intervalUpdate.Seconds.ToString());

            config.Save(ConfigurationSaveMode.Modified);

            ConfigurationManager.RefreshSection("appSettings");
        }
    }
}
