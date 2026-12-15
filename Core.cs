using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Threading;

namespace PASPAS
{
    public static class Core
    {
        public static int FileCount = 0;
        public static int RejectCount = 0;
        public static int AccessError = 0;
        public static long CleanedBytes = 0;
        public static int SelectedThread = 0;

        public static long ElapsedMilliseconds => _runStopwatch.ElapsedMilliseconds;

        private static readonly Stopwatch _runStopwatch = new Stopwatch();
        private static HashSet<string> rejectedFiles = new HashSet<string>();

        public static Action<string[]> OnLogUpdate;
        public static Action<int, int, int, long, long> OnStatsUpdate;
        public static Action<bool> OnProcessFinished;
        public static Action<string> OnUninstallLog;
        public static Action<List<ProgramItem>> OnProgramsLoaded;
        public static Action<string, int> OnRegistryCountUpdated;
        public static Action OnRegistryCleanFinished;

        private static List<string> _logBuffer = new List<string>();
        private static Stopwatch _uiStopwatch = Stopwatch.StartNew();

        private static void LogStats()
        {
            _logBuffer.Add($"{DateTime.Now:HH:mm:ss} -> {FileCount} / {RejectCount} / {AccessError}");
            _logBuffer.Add("");
            FlushLogs();
            OnStatsUpdate?.Invoke(FileCount, RejectCount, AccessError, CleanedBytes, _runStopwatch.ElapsedMilliseconds);
        }

        private static void AddLog(string log)
        {
            _logBuffer.Add(log);
            if (_uiStopwatch.ElapsedMilliseconds > 30)
            {
                FlushLogs();
                OnStatsUpdate?.Invoke(FileCount, RejectCount, AccessError, CleanedBytes, _runStopwatch.ElapsedMilliseconds);
                _uiStopwatch.Restart();
            }
        }

        private static void FlushLogs()
        {
            if (_logBuffer.Count > 0)
            {
                OnLogUpdate?.Invoke(_logBuffer.ToArray());
                _logBuffer.Clear();
            }
        }

        private static bool IsCancelled(CancellationToken token) => token.IsCancellationRequested;

        private static long GetFileSize(string path)
        {
            try { return new FileInfo(path).Length; } catch { return 0; }
        }

        private static long GetDirectorySize(string path)
        {
            long total = 0;
            try
            {
                var options = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true };
                foreach (string file in Directory.EnumerateFiles(path, "*", options))
                    total += GetFileSize(file);
            }
            catch { }
            return total;
        }

        // cleaner/analysis

        public static void StartCleaning(CancellationToken token) => RunProcess(token, false);
        public static void StartAnalysis(CancellationToken token) => RunProcess(token, true);

        private static void RunProcess(CancellationToken token, bool isAnalysis)
        {
            FileCount = 0;
            RejectCount = 0;
            AccessError = 0;
            CleanedBytes = 0;
            rejectedFiles.Clear();
            _runStopwatch.Restart();

            if (SelectedThread == 1) ThreadBasic(isAnalysis, token);
            else if (SelectedThread == 2) ThreadAdvanced(isAnalysis, token);
            else if (SelectedThread == 3) ThreadSpecial(isAnalysis, token);

            OnProcessFinished?.Invoke(true);
        }

        private static void ThreadBasic(bool isAnalysis, CancellationToken token)
        {
            foreach (string ext in Globals.TemporaryExtensions) ProcessFiles(Globals.FolderIndex["WinTemp"], ext, isAnalysis, token);
            foreach (string ext in Globals.TemporaryExtensions) ProcessFiles(Globals.FolderIndex["WinTemp2"], ext, isAnalysis, token);
            ProcessAllDirectories(Globals.FolderIndex["WinTemp2"], isAnalysis, token);
            LogStats();

            ProcessSingleDirectory(Globals.FolderIndex["DownloadedInstallations"], isAnalysis, token);
            LogStats();

            ProcessFiles(Globals.FolderIndex["PreviewCache"], ".db", isAnalysis, token);
            ProcessSingleFile(Globals.FolderIndex["IconCacheDir"], "IconCache.db", isAnalysis, token);
            LogStats();

            ProcessSingleDirectory(Globals.FolderIndex["Logs"], isAnalysis, token);
            ProcessSingleDirectory(Globals.FolderIndex["Logs2"], isAnalysis, token);
            LogStats();

            ProcessSingleFile(Globals.FolderIndex["UpdateReport"], "ReportingEvents.log", isAnalysis, token);
            LogStats();
        }

        private static void ThreadAdvanced(bool isAnalysis, CancellationToken token)
        {
            ThreadBasic(isAnalysis, token);

            if (!isAnalysis && Properties.Settings.Default.Clipboard)
            {
                ClipboardClear();
            }

            ProcessFiles(Globals.FolderIndex["SystemCache"], ".db", isAnalysis, token);
            LogStats();

            ProcessFiles(Globals.FolderIndex["LiveKernelReports"], ".dmp", isAnalysis, token);
            ProcessFiles(Globals.FolderIndex["LiveKernelNDIS"], ".dmp", isAnalysis, token);
            ProcessFiles(Globals.FolderIndex["CrashDumps"], ".dmp", isAnalysis, token);
            ProcessFiles(Globals.FolderIndex["MiniDumps"], ".dmp", isAnalysis, token);
            LogStats();

            ProcessFiles(Globals.FolderIndex["Prefetch"], ".pf", isAnalysis, token);
            LogStats();

            ProcessSingleFile(Globals.FolderIndex["FontCache"], "FNTCACHE.DAT", isAnalysis, token);
            LogStats();

            ProcessSingleDirectory(Globals.FolderIndex["DownloadCache"], isAnalysis, token);
            LogStats();
        }

        private static void ThreadSpecial(bool isAnalysis, CancellationToken token)
        {
            if (!isAnalysis && Properties.Settings.Default.Clipboard)
            {
                ClipboardClear();
            }

            if (Properties.Settings.Default.TemporaryFiles)
            {
                foreach (string ext in Globals.TemporaryExtensions) ProcessFiles(Globals.FolderIndex["WinTemp"], ext, isAnalysis, token);
                foreach (string ext in Globals.TemporaryExtensions) ProcessFiles(Globals.FolderIndex["WinTemp2"], ext, isAnalysis, token);
                ProcessAllDirectories(Globals.FolderIndex["WinTemp2"], isAnalysis, token);
                LogStats();
            }
            if (Properties.Settings.Default.DownloadedInstallations) { ProcessSingleDirectory(Globals.FolderIndex["DownloadedInstallations"], isAnalysis, token); LogStats(); }
            if (Properties.Settings.Default.RecentlyUsed)
            {
                ProcessFiles(Globals.FolderIndex["RecentFiles"], ".lnk", isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["RecentFiles2"], ".automaticDestinations-ms", isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["RecentFiles3"], ".customDestinations-ms", isAnalysis, token);
                LogStats();
            }
            if (Properties.Settings.Default.PreviewCache) { ProcessFiles(Globals.FolderIndex["PreviewCache"], ".db", isAnalysis, token); ProcessSingleFile(Globals.FolderIndex["IconCacheDir"], "IconCache.db", isAnalysis, token); LogStats(); }
            if (!isAnalysis && Properties.Settings.Default.DNSCache)
            {
                DNSCacheRefresh();
            }

            if (Properties.Settings.Default.Logs)
            {
                ProcessSingleDirectory(Globals.FolderIndex["Logs"], isAnalysis, token);
                ProcessSingleDirectory(Globals.FolderIndex["Logs2"], isAnalysis, token);
                ProcessSingleFile(Globals.FolderIndex["UpdateReport"], "ReportingEvents.log", isAnalysis, token);
                LogStats();
            }
            if (Properties.Settings.Default.SystemCache)
            {
                ProcessFiles(Globals.FolderIndex["SystemCache"], ".db", isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["TokenBrokerCache"], null, isAnalysis, token);
                LogStats();
            }
            if (Properties.Settings.Default.MemoryDumps)
            {
                ProcessFiles(Globals.FolderIndex["LiveKernelReports"], ".dmp", isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["LiveKernelNDIS"], ".dmp", isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["CrashDumps"], ".dmp", isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["MiniDumps"], ".dmp", isAnalysis, token);
                LogStats();
            }
            if (Properties.Settings.Default.Prefetch) { ProcessFiles(Globals.FolderIndex["Prefetch"], ".pf", isAnalysis, token); LogStats(); }
            if (Properties.Settings.Default.FontCache) { ProcessSingleFile(Globals.FolderIndex["FontCache"], "FNTCACHE.DAT", isAnalysis, token); LogStats(); }
            if (Properties.Settings.Default.DownloadCache) { ProcessSingleDirectory(Globals.FolderIndex["DownloadCache"], isAnalysis, token); LogStats(); }
            if (Properties.Settings.Default.OldWindows) { ProcessSingleDirectory(Globals.FolderIndex["OldWindows"], isAnalysis, token); LogStats(); }
            if (Properties.Settings.Default.SysLogErrorRep)
            {
                ProcessFiles(Globals.FolderIndex["CryptnetUrlCacheContent"], null, isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["CryptnetUrlCacheMetaData"], null, isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["NetworkServiceTemp"], null, isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["waasmedicLog"], ".etl", isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["NetSetupLog"], ".etl", isAnalysis, token);
                ProcessAllDirectories(Globals.FolderIndex["ReportArchive"], isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["ReportArchive"], null, isAnalysis, token);
                ProcessAllDirectories(Globals.FolderIndex["ReportQueue"], isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["ReportQueue"], null, isAnalysis, token);
                ProcessAllDirectories(Globals.FolderIndex["WERTemp"], isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["WERTemp"], null, isAnalysis, token);
                LogStats();
            }
            if (Properties.Settings.Default.ShaderCache)
            {
                ProcessAllDirectories(Globals.FolderIndex["D3DSCache"], isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["D3DSCache"], null, isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["NVIDIADXCache"], null, isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["NVIDIAGLCache"], null, isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["AMDDxCache"], null, isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["AMDDxcCache"], null, isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["IntelShaderCache"], null, isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["QualcommShaderCache"], null, isAnalysis, token);
                LogStats();
            }
            if (!isAnalysis && Properties.Settings.Default.DeliveryOptimization)
            {
                DeliveryOptimizationFlush();
                LogStats();
            }
            if (Properties.Settings.Default.LegacyWebCache)
            {
                ProcessAllDirectories(Globals.FolderIndex["LegacyINetCache"], isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["LegacyINetCache"], null, isAnalysis, token);
                ProcessAllDirectories(Globals.FolderIndex["LegacyINetCookies"], isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["LegacyINetCookies"], null, isAnalysis, token);
                ProcessFiles(Globals.FolderIndex["LegacyWebCache"], null, isAnalysis, token);
                LogStats();
            }
            if (Properties.Settings.Default.CBSLogs)
            {
                ProcessFiles(Globals.FolderIndex["CBSLogs"], null, isAnalysis, token);
                LogStats();
            }
        }

        private static void ProcessFiles(string directory, string extension, bool isAnalysis, CancellationToken token)
        {
            try
            {
                string path = Path.Combine(Globals.SystemDirectory, directory);
                if (!Directory.Exists(path)) return;

                foreach (string file in Directory.EnumerateFiles(path))
                {
                    if (IsCancelled(token)) return;
                    if (rejectedFiles.Contains(file)) continue;

                    bool matchesExtension = string.IsNullOrEmpty(extension) ||
                        Path.GetExtension(file).Equals(extension, StringComparison.OrdinalIgnoreCase);
                    if (!matchesExtension) continue;

                    long fileSize = GetFileSize(file);

                    bool success = true;
                    if (!isAnalysis) { try { File.Delete(file); } catch { success = false; } }

                    if (success) { FileCount++; CleanedBytes += fileSize; AddLog($"{FileCount} | {file}"); }
                    else { RejectCount++; rejectedFiles.Add(file); AddLog($"X | {file}"); }
                }
            }
            catch { AccessError++; }
        }

        private static void ProcessAllDirectories(string directory, bool isAnalysis, CancellationToken token)
        {
            try
            {
                string path = Path.Combine(Globals.SystemDirectory, directory);
                if (!Directory.Exists(path)) return;

                foreach (string dir in Directory.EnumerateDirectories(path))
                {
                    if (IsCancelled(token)) return;
                    if (rejectedFiles.Contains(dir)) continue;

                    long dirSize = GetDirectorySize(dir);

                    bool success = true;
                    if (!isAnalysis) { try { Directory.Delete(dir, true); } catch { success = false; } }

                    if (success) { FileCount++; CleanedBytes += dirSize; AddLog($"{FileCount} | {dir}"); }
                    else { RejectCount++; rejectedFiles.Add(dir); AddLog($"X | {dir}"); }
                }
            }
            catch { AccessError++; }
        }

        private static void ProcessSingleDirectory(string directory, bool isAnalysis, CancellationToken token)
        {
            string fullPath = Path.Combine(Globals.SystemDirectory, directory);
            try
            {
                if (!Directory.Exists(fullPath)) return;

                long dirSize = GetDirectorySize(fullPath);

                bool success = true;
                if (!isAnalysis) { try { Directory.Delete(fullPath, true); } catch { success = false; } }

                if (success) { FileCount++; CleanedBytes += dirSize; AddLog($"{FileCount} | {directory}"); }
                else { RejectCount++; AddLog($"X | {directory}"); }
            }
            catch { AccessError++; }
        }

        private static void ProcessSingleFile(string directory, string file, bool isAnalysis, CancellationToken token)
        {
            string fullPath = Path.Combine(Globals.SystemDirectory, directory, file);
            try
            {
                if (!File.Exists(fullPath)) return;

                long fileSize = GetFileSize(fullPath);

                bool success = true;
                if (!isAnalysis) { try { File.Delete(fullPath); } catch { success = false; } }

                if (success) { FileCount++; CleanedBytes += fileSize; AddLog($"{FileCount} | {fullPath}"); }
                else { RejectCount++; AddLog($"X | {fullPath}"); }
            }
            catch { AccessError++; }
        }

        private static void ClipboardClear()
        {
            try
            {
                AddLog("---> clip.exe");
                Process.Start(new ProcessStartInfo { FileName = "clip.exe", WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true, UseShellExecute = false });
            }
            catch { RejectCount++; }
        }

        private static void DNSCacheRefresh()
        {
            try
            {
                AddLog("---> ipconfig.exe");
                AddLog("- /flushdns");
                Process.Start(new ProcessStartInfo { FileName = "ipconfig.exe", Arguments = "/flushdns", WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true, UseShellExecute = false });
            }
            catch { RejectCount++; }
        }

        private static void DeliveryOptimizationFlush()
        {
            try
            {
                AddLog("---> powershell.exe");
                AddLog("- Delete-DeliveryOptimizationCache -Force");
                using Process flushProcess = Process.Start(new ProcessStartInfo { FileName = "powershell.exe", Arguments = "-NoProfile -Command Delete-DeliveryOptimizationCache -Force", WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true, UseShellExecute = false });
                flushProcess.WaitForExit();
            }
            catch { RejectCount++; }
        }

        // tweaks

        public static bool ApplyServicesManual()
        {
            try
            {
                using RegistryKey servicesRoot = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services");
                if (servicesRoot == null) return false;

                string[] allServiceNames = servicesRoot.GetSubKeyNames();
                using RegistryKey backupRoot = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\PASPAS\ServiceBackup", true);

                foreach (var cfg in Globals.ServiceConfigurations)
                {
                    int startVal = 3;
                    if (cfg.Value == "Automatic" || cfg.Value == "AutomaticDelayedStart") startVal = 2;
                    else if (cfg.Value == "Disabled") startVal = 4;

                    bool isDelayed = (cfg.Value == "AutomaticDelayedStart");
                    string targetName = cfg.Key;
                    bool isWildcard = targetName.EndsWith("*");

                    foreach (string actualServiceName in allServiceNames)
                    {
                        bool isMatch = isWildcard ? actualServiceName.StartsWith(targetName.TrimEnd('*'), StringComparison.OrdinalIgnoreCase)
                                                  : string.Equals(actualServiceName, targetName, StringComparison.OrdinalIgnoreCase);

                        if (isMatch)
                        {
                            try
                            {
                                using RegistryKey svcKey = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{actualServiceName}", true);
                                if (svcKey != null)
                                {
                                    object currentStart = svcKey.GetValue("Start");
                                    if (currentStart != null && backupRoot.GetValue(actualServiceName) == null)
                                        backupRoot.SetValue(actualServiceName, currentStart, RegistryValueKind.DWord);

                                    object currentDelayed = svcKey.GetValue("DelayedAutostart");
                                    if (currentDelayed != null && backupRoot.GetValue(actualServiceName + "|DelayedAutostart") == null)
                                        backupRoot.SetValue(actualServiceName + "|DelayedAutostart", currentDelayed, RegistryValueKind.DWord);

                                    svcKey.SetValue("Start", startVal, RegistryValueKind.DWord);
                                    if (isDelayed) svcKey.SetValue("DelayedAutostart", 1, RegistryValueKind.DWord);
                                    else svcKey.DeleteValue("DelayedAutostart", false);
                                }
                            }
                            catch { }
                        }
                    }
                }
                return true;
            }
            catch { return false; }
        }

        public static bool RevertServices()
        {
            try
            {
                using RegistryKey backupRoot = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\PASPAS\ServiceBackup");
                if (backupRoot == null) return false;

                foreach (string valueName in backupRoot.GetValueNames())
                {
                    if (backupRoot.GetValue(valueName) is not int storedValue) continue;

                    string serviceName = valueName;
                    string registryValueName = "Start";
                    int separatorIndex = valueName.IndexOf("|DelayedAutostart", StringComparison.Ordinal);
                    if (separatorIndex >= 0)
                    {
                        serviceName = valueName.Substring(0, separatorIndex);
                        registryValueName = "DelayedAutostart";
                    }

                    using RegistryKey svcKey = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{serviceName}", true);
                    svcKey?.SetValue(registryValueName, storedValue, RegistryValueKind.DWord);
                }

                Registry.CurrentUser.DeleteSubKeyTree(@"SOFTWARE\PASPAS\ServiceBackup");
                return true;
            }
            catch { return false; }
        }

        public static bool RevertTelemetry()
        {
            try
            {
                string autoLoggerDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Diagnosis\ETLLogs\AutoLogger");
                using Process restoreProcess = Process.Start(new ProcessStartInfo { FileName = "icacls.exe", Arguments = $"\"{autoLoggerDir}\" /remove:d SYSTEM", WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true, UseShellExecute = false });
                restoreProcess.WaitForExit();
                using RegistryKey spynetKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows Defender\Spynet", true);
                spynetKey?.DeleteValue("SubmitSamplesConsent", false);
                return true;
            }
            catch { return false; }
        }

        public static bool RevertActivity()
        {
            try
            {
                using RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\System", true);
                key?.DeleteValue("EnableActivityFeed", false);
                key?.DeleteValue("PublishUserActivities", false);
                key?.DeleteValue("UploadUserActivities", false);
                return true;
            }
            catch { return false; }
        }

        public static bool ApplyDisableTelemetry()
        {
            try
            {
                string autoLoggerDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Diagnosis\ETLLogs\AutoLogger");
                string etlFile = Path.Combine(autoLoggerDir, "AutoLogger-Diagtrack-Listener.etl");

                if (File.Exists(etlFile)) File.Delete(etlFile);
                Process.Start("icacls.exe", $"\"{autoLoggerDir}\" /deny SYSTEM:(OI)(CI)F")?.WaitForExit();

                using RegistryKey spynetKey = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Policies\Microsoft\Windows Defender\Spynet", true);
                spynetKey.SetValue("SubmitSamplesConsent", 2, RegistryValueKind.DWord);

                return true;
            }
            catch { return false; }
        }

        public static bool ApplyDisableActivity()
        {
            try
            {
                using RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Policies\Microsoft\Windows\System", true);
                key.SetValue("EnableActivityFeed", 0, RegistryValueKind.DWord);
                key.SetValue("PublishUserActivities", 0, RegistryValueKind.DWord);
                key.SetValue("UploadUserActivities", 0, RegistryValueKind.DWord);
                return true;
            }
            catch { return false; }
        }

        // tweaks (revertible)

        private static void SetDWord(RegistryKey root, string path, string name, int value)
        {
            using RegistryKey key = root.CreateSubKey(path, true);
            key.SetValue(name, value, RegistryValueKind.DWord);
        }

        private static void DeleteValue(RegistryKey root, string path, string name)
        {
            using RegistryKey key = root.OpenSubKey(path, true);
            key?.DeleteValue(name, false);
        }

        public static bool ApplyConsumerFeatures()
        {
            try { SetDWord(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", 1); return true; }
            catch { return false; }
        }

        public static bool RevertConsumerFeatures()
        {
            try { DeleteValue(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures"); return true; }
            catch { return false; }
        }

        public static bool ApplyWidgets()
        {
            try
            {
                SetDWord(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", 0);
                SetDWord(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0);
                return true;
            }
            catch { return false; }
        }

        public static bool RevertWidgets()
        {
            try
            {
                DeleteValue(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa");
                DeleteValue(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests");
                return true;
            }
            catch { return false; }
        }

        public static bool ApplyStoreRecommendations()
        {
            try
            {
                SetDWord(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations", 0);
                SetDWord(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1);
                return true;
            }
            catch { return false; }
        }

        public static bool RevertStoreRecommendations()
        {
            try
            {
                DeleteValue(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations");
                DeleteValue(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions");
                return true;
            }
            catch { return false; }
        }

        public static bool ApplyUTC()
        {
            try { SetDWord(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\TimeZoneInformation", "RealTimeIsUniversal", 1); return true; }
            catch { return false; }
        }

        public static bool RevertUTC()
        {
            try { DeleteValue(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\TimeZoneInformation", "RealTimeIsUniversal"); return true; }
            catch { return false; }
        }

        public static bool ApplyLocation()
        {
            try
            {
                using RegistryKey consent = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", true);
                consent.SetValue("Value", "Deny", RegistryValueKind.String);
                SetDWord(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Sensor\Overrides\{BFA794E4-F964-4FDB-90F6-51056BFE4B44}", "SensorPermissionState", 0);
                SetDWord(Registry.LocalMachine, @"SYSTEM\Maps", "AutoUpdateEnabled", 0);
                SetDWord(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\lfsvc", "Start", 4);
                return true;
            }
            catch { return false; }
        }

        public static bool RevertLocation()
        {
            try
            {
                using RegistryKey consent = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", true);
                consent.SetValue("Value", "Allow", RegistryValueKind.String);
                SetDWord(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Sensor\Overrides\{BFA794E4-F964-4FDB-90F6-51056BFE4B44}", "SensorPermissionState", 1);
                SetDWord(Registry.LocalMachine, @"SYSTEM\Maps", "AutoUpdateEnabled", 1);
                SetDWord(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\lfsvc", "Start", 3);
                return true;
            }
            catch { return false; }
        }

        public static bool CreateRestorePoint()
        {
            try
            {
                using Process restoreProcess = Process.Start(new ProcessStartInfo
                {
                    FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                    Arguments = "-NoProfile -NonInteractive -Command \"Checkpoint-Computer -Description 'PASPAS' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop -WarningAction Stop\"",
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
                restoreProcess.WaitForExit();
                return restoreProcess.ExitCode == 0;
            }
            catch { return false; }
        }

        // uninstaller

        public enum UninstallerKind { Unknown, Msi, Inno, Nsis }

        public class ProgramItem
        {
            public string Name;
            public string Publisher;
            public string DisplayVersion;
            public string InstallLocation;
            public string UninstallString;
            public string QuietUninstallString;
            public string RegistryKeyName;
            public string RegistryPath;
            public RegistryKey Root;
            public DateTime Date;
            public long EstimatedSizeKB;
            public bool IsOrphaned;
            public bool IsMachineScope;
            public UninstallerKind Kind;
            public override string ToString() => Name;
        }

        public class LeftoverItem
        {
            public string Path;
            public string Type;
            public int Level;
            public string MatchKind;
            public RegistryKey Root;
            public string SubKey;
        }

        public class UninstallerJobStatus
        {
            public const int Pending = 0;
            public const int Running = 1;
            public const int Validating = 2;
            public const int Uninstalled = 3;
            public const int Failed = 4;
            public const int Cancelled = 5;
        }

        public static Action<ProgramItem, int> OnUninstallJobStatus;
        public static Action OnUninstallBatchFinished;
        private static int _uninstallRunning;

        public static bool IsElevated()
        {
            using WindowsIdentity identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }

        private static readonly HashSet<string> JunkTokenWhitelist = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "microsoft", "windows", "common", "files", "program", "intel", "nvidia", "amd", "realtek", "qualcomm",
            "update", "updates", "sdk", "redistributable", "temp", "cache", "data", "shared", "tools", "runtime",
            "driver", "drivers", "app", "apps", "software", "pro", "free", "lite", "setup", "install", "uninstall",
            "x64", "x86", "corp", "ltd", "inc", "llc", "team", "systems", "technologies"
        };

        public static void LoadPrograms()
        {
            List<ProgramItem> programs = new List<ProgramItem>();
            string[][] sources =
            {
                new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", "M" },
                new[] { @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", "M" },
                new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", "U" },
                new[] { @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", "U" }
            };

            foreach (var source in sources)
            {
                RegistryKey root = source[1] == "M" ? Registry.LocalMachine : Registry.CurrentUser;
                ReadFromKey(root, source[0], source[1] == "M", programs);
            }

            programs.Sort((p1, p2) => string.Compare(p1.Name, p2.Name, StringComparison.OrdinalIgnoreCase));

            OnProgramsLoaded?.Invoke(programs);
        }

        private static void ReadFromKey(RegistryKey root, string path, bool machineScope, List<ProgramItem> programs)
        {
            using RegistryKey key = root.OpenSubKey(path);
            if (key == null) return;

            foreach (var subKeyName in key.GetSubKeyNames())
            {
                using RegistryKey subKey = key.OpenSubKey(subKeyName);
                if (subKey == null) continue;

                string name = subKey.GetValue("DisplayName") as string;
                string uninstallString = subKey.GetValue("UninstallString") as string;
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(uninstallString)) continue;

                object systemComponent = subKey.GetValue("SystemComponent");
                if (systemComponent is int sc && sc == 1) continue;

                string installLocation = subKey.GetValue("InstallLocation") as string ?? "";
                string installDateStr = subKey.GetValue("InstallDate") as string;
                DateTime installDate = DateTime.MinValue;
                if (DateTime.TryParseExact(installDateStr, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                    installDate = parsedDate;

                long estimatedSize = 0;
                try { estimatedSize = Convert.ToInt64(subKey.GetValue("EstimatedSize") ?? 0L); } catch { }

                string uninstallerFile = ExtractFileName(uninstallString).ToLowerInvariant();
                UninstallerKind kind = UninstallerKind.Unknown;
                if (uninstallString.IndexOf("msiexec", StringComparison.OrdinalIgnoreCase) >= 0) kind = UninstallerKind.Msi;
                else if (System.Text.RegularExpressions.Regex.IsMatch(uninstallerFile, @"^unins\d+\.exe$")) kind = UninstallerKind.Inno;
                else if (uninstallerFile == "un.exe" || uninstallerFile == "uninst.exe" || uninstallerFile == "uninstall.exe" || uninstallerFile.StartsWith("uninstall ")) kind = UninstallerKind.Nsis;

                bool isOrphaned = !string.IsNullOrEmpty(installLocation) && !Directory.Exists(installLocation.TrimEnd('\\'));

                programs.Add(new ProgramItem
                {
                    Name = name,
                    Publisher = subKey.GetValue("Publisher") as string ?? "",
                    DisplayVersion = subKey.GetValue("DisplayVersion") as string ?? "",
                    InstallLocation = installLocation,
                    UninstallString = uninstallString,
                    QuietUninstallString = subKey.GetValue("QuietUninstallString") as string,
                    RegistryKeyName = subKeyName,
                    RegistryPath = path + @"\" + subKeyName,
                    Root = machineScope ? Registry.LocalMachine : Registry.CurrentUser,
                    Date = installDate,
                    EstimatedSizeKB = estimatedSize,
                    IsOrphaned = isOrphaned,
                    IsMachineScope = machineScope,
                    Kind = kind
                });
            }
        }

        private static string ExtractFileName(string command)
        {
            if (string.IsNullOrEmpty(command)) return "";
            string fileName = command.Trim();
            if (fileName.StartsWith('"'))
            {
                int endQuote = fileName.IndexOf('"', 1);
                if (endQuote > 0) return Path.GetFileName(fileName.Substring(1, endQuote - 1));
                return fileName.Trim('"');
            }
            int spaceIndex = fileName.IndexOf(' ');
            if (spaceIndex > 0) fileName = fileName.Substring(0, spaceIndex);
            return Path.GetFileName(fileName);
        }

        private static void SeparateCommand(string command, out string fileName, out string arguments)
        {
            fileName = command?.Trim() ?? "";
            arguments = "";
            if (string.IsNullOrEmpty(fileName)) return;

            if (fileName.StartsWith('"'))
            {
                int endQuote = fileName.IndexOf('"', 1);
                if (endQuote > 0)
                {
                    arguments = fileName.Substring(endQuote + 1).Trim();
                    fileName = fileName.Substring(1, endQuote - 1);
                }
            }
            else
            {
                int spaceIndex = fileName.IndexOf(' ');
                if (spaceIndex > 0)
                {
                    arguments = fileName.Substring(spaceIndex + 1).Trim();
                    fileName = fileName.Substring(0, spaceIndex);
                }
            }
        }

        public static bool BuildUninstallCommand(ProgramItem item, bool quiet, out string fileName, out string arguments)
        {
            fileName = "";
            arguments = "";

            if (quiet)
            {
                if (!string.IsNullOrEmpty(item.QuietUninstallString))
                {
                    SeparateCommand(item.QuietUninstallString, out fileName, out arguments);
                    return true;
                }
                if (item.Kind == UninstallerKind.Msi)
                {
                    var guid = System.Text.RegularExpressions.Regex.Match(item.UninstallString, @"\{[0-9A-Fa-f\-]{36}\}");
                    if (guid.Success) { fileName = Path.Combine(Environment.SystemDirectory, "msiexec.exe"); arguments = $"/X{guid.Value} /qn /norestart"; return true; }
                }
                if (item.Kind == UninstallerKind.Inno)
                {
                    SeparateCommand(item.UninstallString, out fileName, out arguments);
                    arguments = (arguments + " /VERYSILENT /NORESTART").Trim();
                    return true;
                }
                if (item.Kind == UninstallerKind.Nsis)
                {
                    SeparateCommand(item.UninstallString, out fileName, out arguments);
                    arguments = (arguments + " /S").Trim();
                    return true;
                }
                return false;
            }

            SeparateCommand(item.UninstallString, out fileName, out arguments);
            return !string.IsNullOrEmpty(fileName);
        }

        private static bool UninstallerEntryGone(ProgramItem item)
        {
            try
            {
                using RegistryKey key = item.Root.OpenSubKey(item.RegistryPath);
                return key == null;
            }
            catch { return false; }
        }

        public static void RunUninstallBatch(List<ProgramItem> items, bool quiet, bool simulate, Action<ProgramItem, int> statusChanged, Action<string> log, CancellationToken token = default, bool restorePoint = false)
        {
            if (Interlocked.CompareExchange(ref _uninstallRunning, 1, 0) != 0) return;
            try
            {
                if (!simulate && !IsElevated())
                {
                    log?.Invoke(Language.Get("Uninstall_AdminHint"));
                    foreach (ProgramItem item in items) statusChanged?.Invoke(item, UninstallerJobStatus.Failed);
                    return;
                }
                if (!simulate && restorePoint && !token.IsCancellationRequested && !CreateRestorePoint())
                {
                    log?.Invoke(Language.Get("Uninstall_RestoreFailed"));
                    foreach (ProgramItem item in items) statusChanged?.Invoke(item, UninstallerJobStatus.Cancelled);
                    return;
                }
                RunUninstallJobs(items, quiet, simulate, statusChanged, log, token);
            }
            finally
            {
                Interlocked.Exchange(ref _uninstallRunning, 0);
                OnUninstallBatchFinished?.Invoke();
            }
        }

        private static void RunUninstallJobs(List<ProgramItem> items, bool quiet, bool simulate, Action<ProgramItem, int> statusChanged, Action<string> log, CancellationToken token)
        {
            foreach (ProgramItem item in items)
            {
                if (token.IsCancellationRequested) { statusChanged?.Invoke(item, UninstallerJobStatus.Cancelled); continue; }

                statusChanged?.Invoke(item, UninstallerJobStatus.Running);

                string fileName = "", arguments = "";
                bool isQuietRun = quiet && BuildUninstallCommand(item, true, out fileName, out arguments);
                if (!isQuietRun && !BuildUninstallCommand(item, false, out fileName, out arguments))
                {
                    statusChanged?.Invoke(item, UninstallerJobStatus.Failed);
                    continue;
                }

                if (simulate)
                {
                    log?.Invoke($"{Language.Get("Log_Started")}: {item.Name}");
                    statusChanged?.Invoke(item, UninstallerJobStatus.Uninstalled);
                    continue;
                }

                if (token.IsCancellationRequested)
                {
                    statusChanged?.Invoke(item, UninstallerJobStatus.Cancelled);
                    continue;
                }

                log?.Invoke($"{Language.Get("Log_Started")}: {item.Name}");

                int exitCode;
                try
                {
                    using Process uninstallProcess = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = fileName,
                            Arguments = arguments,
                            UseShellExecute = !isQuietRun,
                            WindowStyle = isQuietRun ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal,
                            CreateNoWindow = isQuietRun
                        }
                    };
                    if (!uninstallProcess.Start())
                    {
                        statusChanged?.Invoke(item, UninstallerJobStatus.Failed);
                        continue;
                    }
                    if (!uninstallProcess.WaitForExit(90000))
                    {
                        log?.Invoke($"{Language.Get("Uninstall_Waiting")}: {item.Name}");
                        uninstallProcess.WaitForExit();
                    }
                    exitCode = uninstallProcess.ExitCode;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                    log?.Invoke($"{Language.Get("Log_Failed")}: {item.Name}");
                    statusChanged?.Invoke(item, UninstallerJobStatus.Failed);
                    continue;
                }

                statusChanged?.Invoke(item, UninstallerJobStatus.Validating);

                bool entryGone = UninstallerEntryGone(item);
                if (!entryGone && exitCode == 0)
                {
                    // Some uninstallers (Squirrel/Electron) exit immediately and finish in child processes; poll for completion
                    var pollSw = System.Diagnostics.Stopwatch.StartNew();
                    while (!entryGone && pollSw.ElapsedMilliseconds < 60000)
                    {
                        Thread.Sleep(2000);
                        entryGone = UninstallerEntryGone(item);
                    }
                }

                if (exitCode == 0 && entryGone)
                {
                    statusChanged?.Invoke(item, UninstallerJobStatus.Uninstalled);
                    log?.Invoke($"{Language.Get("Log_Uninstalled")}: {item.Name}");
                }
                else
                {
                    statusChanged?.Invoke(item, UninstallerJobStatus.Failed);
                    Debug.WriteLine($"{item.Name}: {exitCode}");
                    log?.Invoke($"{Language.Get(exitCode == 0 ? "Uninstall_Unverified" : "Log_Failed")}: {item.Name}");
                }
            }
        }

        private static string NormalizeToken(string text)
        {
            string normalized = System.Text.RegularExpressions.Regex.Replace(text ?? "", @"\d+(\.\d+)+", " ");
            normalized = System.Text.RegularExpressions.Regex.Replace(normalized, "[^A-Za-zÇĞİÖŞÜçğıöşü0-9 ]", " ");
            return normalized.Trim();
        }

        private static string[] GetSearchTokens(ProgramItem item)
        {
            var tokens = new List<string>();
            foreach (string part in NormalizeToken(item.Name).Split(' ', StringSplitOptions.RemoveEmptyEntries))
                if (part.Length >= 4 && !JunkTokenWhitelist.Contains(part)) tokens.Add(part);
            if (tokens.Count == 0)
                foreach (string part in NormalizeToken(item.Publisher).Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    if (part.Length >= 5 && !JunkTokenWhitelist.Contains(part)) tokens.Add(part);
            return tokens.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        private static int RateFolderName(string folderName, string[] tokens, ProgramItem item)
        {
            string normalized = NormalizeToken(folderName);
            if (string.IsNullOrEmpty(normalized)) return -1;

            string nameTrimmed = NormalizeToken(item.Name);
            if (!string.IsNullOrEmpty(nameTrimmed) && string.Equals(normalized, nameTrimmed, StringComparison.OrdinalIgnoreCase)) return 2;

            if (tokens.Length > 0 && tokens.All(t => normalized.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                string publisherHead = NormalizeToken(item.Publisher).Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                if (!string.IsNullOrEmpty(publisherHead) && publisherHead.Length >= 4 && normalized.IndexOf(publisherHead, StringComparison.OrdinalIgnoreCase) >= 0)
                    return 2;
                return 1;
            }

            if (tokens.Length == 1 && tokens[0].Length >= 6 && normalized.IndexOf(tokens[0], StringComparison.OrdinalIgnoreCase) >= 0) return 0;
            return -1;
        }

        private sealed class ProtectedFolders
        {
            private readonly HashSet<string> paths = new(StringComparer.OrdinalIgnoreCase);
            private readonly HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);

            public ProtectedFolders()
            {
                foreach (RegistryHive hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
                {
                    using RegistryKey root = RegistryKey.OpenBaseKey(hive, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Registry32);
                    ReadEntries(root, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
                    if (Environment.Is64BitOperatingSystem)
                        ReadEntries(root, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall");
                }
            }

            private void ReadEntries(RegistryKey root, string path)
            {
                using RegistryKey key = root.OpenSubKey(path);
                if (key == null) return;
                foreach (string name in key.GetSubKeyNames())
                {
                    using RegistryKey entry = key.OpenSubKey(name);
                    if (entry == null) continue;
                    AddPath(entry.GetValue("InstallLocation") as string);
                    foreach (string field in new[] { "UninstallString", "QuietUninstallString", "DisplayIcon" })
                    {
                        string command = entry.GetValue(field) as string;
                        if (string.IsNullOrWhiteSpace(command)) continue;
                        int end = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                        AddPath(end < 0 ? command : command[..(end + 4)]);
                    }
                    AddName(entry.GetValue("Publisher") as string);
                    AddName(entry.GetValue("DisplayName") as string);
                }
            }

            private void AddName(string value)
            {
                if (string.IsNullOrWhiteSpace(value)) return;
                string normalized = NormalizeToken(value);
                if (normalized.Length == 0) return;
                names.Add(normalized);
                string first = normalized.Split(' ', 2)[0];
                if (first.Length >= 4 && !JunkTokenWhitelist.Contains(first)) names.Add(first);
            }

            private void AddPath(string value)
            {
                if (string.IsNullOrWhiteSpace(value)) return;
                string path = Environment.ExpandEnvironmentVariables(value.Trim().Trim('"'));
                if (!Path.IsPathFullyQualified(path)) return;
                path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
                while (path != null && paths.Add(path)) path = Path.GetDirectoryName(path);
            }

            public bool Contains(string folder)
            {
                string path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
                return paths.Contains(path) || names.Contains(NormalizeToken(Path.GetFileName(path)))
                    || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
            }
        }

        public static List<LeftoverItem> FindLeftovers(ProgramItem item)
        {
            List<LeftoverItem> results = new List<LeftoverItem>();
            string[] tokens = GetSearchTokens(item);
            if (tokens.Length == 0) return results;

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] rootDirs =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                localAppData,
                Path.Combine(localAppData, "Programs"),
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
            };

            ProtectedFolders protectedFolders = null;
            foreach (string rootDir in rootDirs)
            {
                if (string.IsNullOrEmpty(rootDir) || !Directory.Exists(rootDir)) continue;
                try
                {
                    foreach (string dir in Directory.EnumerateDirectories(rootDir))
                    {
                        int level = RateFolderName(Path.GetFileName(dir), tokens, item);
                        if (level < 0) continue;
                        protectedFolders ??= new ProtectedFolders();
                        if (protectedFolders.Contains(dir)) continue;
                        results.Add(new LeftoverItem
                        {
                            Path = dir,
                            Type = "folder",
                            Level = level,
                            MatchKind = level == 2 ? "exact" : "tokens"
                        });
                    }
                }
                catch { }
            }

            var softwareRoots = new[] { (Registry.CurrentUser, "HKCU\\Software"), (Registry.LocalMachine, "HKLM\\Software") };
            foreach (var (softwareKey, displayPath) in softwareRoots)
            {
                try
                {
                    using RegistryKey key = softwareKey.OpenSubKey("Software");
                    if (key == null) continue;
                    foreach (string subName in key.GetSubKeyNames())
                    {
                        int level = RateFolderName(subName, tokens, item);
                        if (level < 0) continue;
                        results.Add(new LeftoverItem
                        {
                            Path = $"{displayPath}\\{subName}",
                            Type = "registry",
                            Level = level,
                            MatchKind = level == 2 ? "exact" : "tokens",
                            Root = softwareKey,
                            SubKey = $@"Software\{subName}"
                        });
                    }
                }
                catch { }
            }

            string[] shortcutDirs =
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs"),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
            };
            foreach (string shortcutDir in shortcutDirs)
            {
                if (string.IsNullOrEmpty(shortcutDir) || !Directory.Exists(shortcutDir)) continue;
                try
                {
                    foreach (string link in Directory.EnumerateFiles(shortcutDir, "*.lnk", SearchOption.AllDirectories))
                    {
                        int level = RateFolderName(Path.GetFileNameWithoutExtension(link), tokens, item);
                        if (level < 0) continue;
                        results.Add(new LeftoverItem { Path = link, Type = "shortcut", Level = level, MatchKind = level == 2 ? "exact" : "tokens" });
                    }
                }
                catch { }
            }

            return results.Take(40).ToList();
        }

        private static void DeleteLeftoverFolder(string path)
        {
            if (new ProtectedFolders().Contains(path)) throw new InvalidOperationException();
            Directory.Delete(path, true);
        }

        public static HashSet<LeftoverItem> DeleteLeftovers(List<LeftoverItem> items, Action<string> log)
        {
            var cleaned = new HashSet<LeftoverItem>();
            if (!IsElevated()) return cleaned;
            foreach (LeftoverItem leftover in items)
            {
                try
                {
                    if (leftover.Type == "folder") DeleteLeftoverFolder(leftover.Path);
                    else if (leftover.Type == "registry")
                    {
                        using RegistryKey parent = leftover.Root.OpenSubKey("Software", true);
                        if (parent == null || !leftover.SubKey.StartsWith(@"Software\", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException();
                        string leafName = leftover.SubKey[@"Software\".Length..];
                        if (string.IsNullOrWhiteSpace(leafName) || leafName.Contains('\\'))
                            throw new InvalidOperationException();
                        parent.DeleteSubKeyTree(leafName, true);
                    }
                    else if (leftover.Type == "shortcut") File.Delete(leftover.Path);
                    else throw new InvalidOperationException();

                    cleaned.Add(leftover);
                    log?.Invoke($"{Language.Get("Log_Uninstalled")}: {leftover.Path}");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                    log?.Invoke($"{Language.Get("Log_Error")}: {leftover.Path}");
                }
            }
            return cleaned;
        }

        // registry

        public static Dictionary<string, List<RegistryItem>> RegistryResults = new();

        public static void ScanRegistry(List<string> categoriesToScan)
        {
            foreach (var categoryName in categoriesToScan)
            {
                if (!Globals.RegistryCategories.ContainsKey(categoryName)) continue;

                var category = Globals.RegistryCategories[categoryName];
                var foundItems = new List<RegistryItem>();

                foreach (var path in category.Paths)
                {
                    RegistryKey key = null;
                    try
                    {
                        key = category.Root.OpenSubKey(path, false);
                    }
                    catch (System.Security.SecurityException)
                    {
                        // MSIX sandbox access error
                        continue;
                    }
                    catch
                    {
                        continue;
                    }

                    if (key == null) continue;
                    using (key)
                    {
                        string[] entries = category.ScanSubKeys ? key.GetSubKeyNames() : key.GetValueNames();

                        foreach (var entry in entries)
                        {
                            string name = entry;

                            if (category.Suffixes != null)
                            {
                                bool matched = false;
                                foreach (var suffix in category.Suffixes)
                                {
                                    if (name.EndsWith(suffix)) { name = name.Substring(0, name.Length - suffix.Length); matched = true; break; }
                                }
                                if (!matched) continue;
                            }

                            bool isExcluded = false;
                            if (category.Excludes != null && category.Excludes.Length > 0)
                            {
                                foreach (var item in category.Excludes)
                                {
                                    if (name.StartsWith(item, StringComparison.OrdinalIgnoreCase) || name.Equals(item, StringComparison.OrdinalIgnoreCase))
                                    {
                                        isExcluded = true;
                                        break;
                                    }
                                }
                            }
                            if (isExcluded) continue;

                            bool isJunk = false;
                            bool skipItem = false;

                            if (category.CheckPids && name.StartsWith("*PID", StringComparison.OrdinalIgnoreCase))
                                isJunk = true;

                            else if (category.CheckNotifyIcons && name.StartsWith("NotifyIconGeneratedAumid_", StringComparison.OrdinalIgnoreCase))
                                isJunk = true;

                            else if (category.CheckFiles && (name.StartsWith("C:\\", StringComparison.OrdinalIgnoreCase) || name.StartsWith('{')) && (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
                            {
                                string filePath = name.Replace('/', '\\');

                                foreach (var kvp in Globals.KnownFolders)
                                {
                                    if (filePath.StartsWith(kvp.Key + "\\")) { filePath = Path.Combine(kvp.Value, filePath.Substring(kvp.Key.Length + 1)); break; }
                                }

                                string lowerPath = filePath.ToLowerInvariant();
                                bool pathExcluded = false;
                                foreach (var p in Globals.SystemPaths) if (lowerPath.Contains(p)) pathExcluded = true;
                                if (!pathExcluded) { foreach (var v in Globals.VendorKeywords) if (lowerPath.Contains(v)) pathExcluded = true; }

                                if (pathExcluded) skipItem = true;
                                else isJunk = !File.Exists(filePath);
                            }

                            else if (category.CheckProgIds)
                            {
                                int lastUnderscore = entry.LastIndexOf('_');
                                if (lastUnderscore > 0)
                                {
                                    string progId = entry.Substring(0, lastUnderscore);
                                    using RegistryKey progKey = Registry.ClassesRoot.OpenSubKey(progId, false);

                                    if (progKey == null) isJunk = true;
                                    else
                                    {
                                        using RegistryKey cmdKey = progKey.OpenSubKey(@"shell\open\command", false);
                                        string cmd = cmdKey?.GetValue("") as string;

                                        if (!string.IsNullOrEmpty(cmd))
                                        {
                                            string exePath = cmd.Trim();
                                            if (exePath.StartsWith('"')) { int endQ = exePath.IndexOf('"', 1); if (endQ > 0) exePath = exePath.Substring(1, endQ - 1); }
                                            else { int spc = exePath.IndexOf(' '); if (spc > 0) exePath = exePath.Substring(0, spc); }

                                            exePath = Environment.ExpandEnvironmentVariables(exePath);
                                            string lowerExe = exePath.ToLowerInvariant();

                                            bool pathExcluded = false;
                                            foreach (var p in Globals.SystemPaths) if (lowerExe.Contains(p)) pathExcluded = true;
                                            if (!pathExcluded) { foreach (var v in Globals.VendorKeywords) if (lowerExe.Contains(v)) pathExcluded = true; }

                                            if (pathExcluded) skipItem = true;
                                            else isJunk = !File.Exists(exePath);
                                        }
                                    }
                                }
                            }

                            else if (category.UnknownIsJunk)
                                isJunk = true;

                            if (skipItem) continue;
                            if (isJunk) foundItems.Add(new RegistryItem { Root = category.Root, Path = path, Name = entry, IsSubKey = category.ScanSubKeys });
                        }
                    }
                }

                RegistryResults[categoryName] = foundItems;
                OnRegistryCountUpdated?.Invoke(categoryName, foundItems.Count);
            }
        }

        public static void CleanRegistryItems(string categoryName, List<RegistryItem> itemsToDelete)
        {
            if (!RegistryResults.ContainsKey(categoryName)) return;

            var deleted = new HashSet<RegistryItem>();
            foreach (var item in itemsToDelete)
            {
                try
                {
                    using RegistryKey key = item.Root.OpenSubKey(item.Path, true);
                    if (key != null)
                    {
                        if (item.IsSubKey) key.DeleteSubKey(item.Name, false);
                        else key.DeleteValue(item.Name, false);
                        deleted.Add(item);
                    }
                }
                catch { }
            }

            var resultList = RegistryResults[categoryName];
            for (int i = resultList.Count - 1; i >= 0; i--)
            {
                if (deleted.Contains(resultList[i])) resultList.RemoveAt(i);
            }

            OnRegistryCountUpdated?.Invoke(categoryName, resultList.Count);
            OnRegistryCleanFinished?.Invoke();
        }
    }
}