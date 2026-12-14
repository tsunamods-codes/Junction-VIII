using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using AppCore;
using AppUI;
using AppUI.Windows;
using Iros.Workshop;
using Newtonsoft.Json.Linq;
using SharpCompress.Archives;
using SharpCompress.Archives.Zip;
using SharpCompress.Common;

namespace AppUI.Classes
{
    public class UpdateChecker
    {
        private FileVersionInfo _currentAppVersion = null;

        private string GetUpdateInfoPath()
        {
            return Path.Combine(Sys.PathToTempFolder, "JunctionVIIIupdateinfo.json");
        }

        public string GetCurrentAppVersion()
        {
            try
            {
                _currentAppVersion = FileVersionInfo.GetVersionInfo(Sys._J8Exe);
            }
            catch (FileNotFoundException)
            {
                _currentAppVersion = null;
            }

            return _currentAppVersion != null ? _currentAppVersion.FileVersion : "0.0.0.0";
        }

        private string GetUpdateChannel(AppUpdateChannelOptions channel)
        {
            switch (channel)
            {
                case AppUpdateChannelOptions.Stable:
                    return "https://api.github.com/repos/tsunamods-codes/Junction-VIII/releases/latest";
                case AppUpdateChannelOptions.Canary:
                    return "https://api.github.com/repos/tsunamods-codes/Junction-VIII/releases/tags/canary";
                default:
                    return "";
            }
        }

        private string GetUpdateVersion(string name)
        {
            return name.Replace("JunctionVIII-v", "");
        }

        private string GetUpdateReleaseUrl(dynamic assets)
        {
            foreach (dynamic asset in assets)
            {
                string url = asset.browser_download_url.Value;

                if (url.Contains("JunctionVIII-v") && url.EndsWith(".exe"))
                    return url;
            }

            return String.Empty;
        }

        private void SwitchToDownloadPanel()
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                MainWindow window = App.Current.MainWindow as MainWindow;

                window.tabCtrlMain.SelectedIndex = 1;
            });
        }

        private void SwitchToModPanel()
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                MainWindow window = App.Current.MainWindow as MainWindow;

                window.tabCtrlMain.SelectedIndex = 0;
            });
        }

        public void CheckForUpdates(AppUpdateChannelOptions channel, bool manualCheck = false)
        {
            DownloadItem download = new DownloadItem()
            {
                Links = new List<string>()
                {
                    LocationUtil.FormatHttpUrl(GetUpdateChannel(channel)),
                },
                SaveFilePath = GetUpdateInfoPath(),
                Category = DownloadCategory.AppUpdate,
                ItemName =
                    $"{ResourceHelper.Get(StringKey.CheckingForUpdatesUsingChannel)} {LocalizedOptionConverter.GetDisplayName(channel)}",
            };

            download.IProc = new Install.InstallProcedureCallback(e =>
            {
                bool success = (e.Error == null && e.Cancelled == false);

                if (success)
                {
                    try
                    {
                        StreamReader file = File.OpenText(download.SaveFilePath);
                        dynamic release = JValue.Parse(file.ReadToEnd());
                        file.Close();
                        File.Delete(download.SaveFilePath);

                        Version curVersion = new Version(GetCurrentAppVersion());
                        Version newVersion = new Version(GetUpdateVersion(release.name.Value));

                        switch (newVersion.CompareTo(curVersion))
                        {
                            case 1: // NEWER
                                if (
                                    MessageDialogWindow
                                        .Show(
                                            string.Format(
                                                ResourceHelper.Get(
                                                    StringKey.AppUpdateIsAvailableMessage
                                                ),
                                                $"{App.GetAppName()} - {App.GetAppVersion()}",
                                                newVersion.ToString()
                                            ),
                                            release.body.Value,
                                            ResourceHelper.Get(StringKey.NewVersionAvailable),
                                            System.Windows.MessageBoxButton.YesNo,
                                            System.Windows.MessageBoxImage.Question
                                        )
                                        .Result == System.Windows.MessageBoxResult.Yes
                                )
                                    DownloadAndExtract(
                                        GetUpdateReleaseUrl(release.assets),
                                        newVersion.ToString()
                                    );
                                break;
                            case 0: // SAME
                                if (manualCheck)
                                    MessageDialogWindow.Show(
                                        string.Format(
                                            ResourceHelper.Get(StringKey.UpdateVersionCurrent),
                                            "Junction VIII"
                                        ),
                                        ResourceHelper.Get(StringKey.UpdateNoUpdateFound),
                                        System.Windows.MessageBoxButton.OK,
                                        System.Windows.MessageBoxImage.Information
                                    );
                                break;
                            case -1: // OLDER
                                if (
                                    MessageDialogWindow
                                        .Show(
                                            string.Format(
                                                ResourceHelper.Get(
                                                    StringKey.UpdateDowngradeConfirm
                                                ),
                                                "Junction VIII",
                                                curVersion,
                                                newVersion
                                            ),
                                            ResourceHelper.Get(StringKey.UpdateFound),
                                            System.Windows.MessageBoxButton.YesNo,
                                            System.Windows.MessageBoxImage.Question
                                        )
                                        .Result == System.Windows.MessageBoxResult.Yes
                                )
                                    DownloadAndExtract(
                                        GetUpdateReleaseUrl(release.assets),
                                        newVersion.ToString()
                                    );
                                break;
                        }
                    }
                    catch (Exception)
                    {
                        MessageDialogWindow.Show(
                            string.Format(
                                ResourceHelper.Get(StringKey.UpdateCheckFailed),
                                "Junction VIII"
                            ),
                            ResourceHelper.Get(StringKey.Error),
                            System.Windows.MessageBoxButton.OK,
                            System.Windows.MessageBoxImage.Error
                        );
                        Sys.Message(
                            new WMessage()
                            {
                                Text = string.Format(
                                    ResourceHelper.Get(StringKey.UpdateParseFailedStatus),
                                    "Junction VIII",
                                    GetUpdateChannel(channel)
                                ),
                                LoggedException = e.Error,
                            }
                        );
                    }
                }
                else
                {
                    MessageDialogWindow.Show(
                        string.Format(
                            ResourceHelper.Get(StringKey.UpdateCheckFailed),
                            "Junction VIII"
                        ),
                        ResourceHelper.Get(StringKey.Error),
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Error
                    );
                    Sys.Message(
                        new WMessage()
                        {
                            Text = string.Format(
                                ResourceHelper.Get(StringKey.UpdateFetchFailedStatus),
                                "Junction VIII",
                                GetUpdateChannel(channel)
                            ),
                            LoggedException = e.Error,
                        }
                    );
                }
            });

            Sys.Downloads.AddToDownloadQueue(download);
        }

        private void DownloadAndExtract(string url, string version)
        {
            if (url != String.Empty)
            {
                SwitchToDownloadPanel();

                DownloadItem download = new DownloadItem()
                {
                    Links = new List<string>() { LocationUtil.FormatHttpUrl(url) },
                    SaveFilePath = Path.Combine(
                        Sys.PathToTempFolder,
                        url.Substring(url.LastIndexOf("/") + 1)
                    ),
                    Category = DownloadCategory.AppUpdate,
                    ItemName = string.Format(
                        ResourceHelper.Get(StringKey.UpdateDownloadingFrom),
                        "Junction VIII",
                        url
                    ),
                };

                download.IProc = new Install.InstallProcedureCallback(e =>
                {
                    bool success = (e.Error == null && e.Cancelled == false);

                    if (success)
                    {
                        SwitchToModPanel();

                        MessageDialogWindow.Show(
                            string.Format(
                                ResourceHelper.Get(StringKey.AppUpdateDownloaded),
                                version
                            ),
                            ResourceHelper.Get(StringKey.UpdateSuccess),
                            System.Windows.MessageBoxButton.OK,
                            System.Windows.MessageBoxImage.Information
                        );
                        Sys.Message(
                            new WMessage()
                            {
                                Text = string.Format(
                                    ResourceHelper.Get(StringKey.UpdateExtractedStatus),
                                    "Junction VIII",
                                    version
                                ),
                            }
                        );

                        StartUpdate(download.SaveFilePath);
                    }
                    else
                    {
                        MessageDialogWindow.Show(
                            string.Format(
                                ResourceHelper.Get(StringKey.UpdateDownloadFailed),
                                "Junction VIII"
                            ),
                            ResourceHelper.Get(StringKey.Error),
                            System.Windows.MessageBoxButton.OK,
                            System.Windows.MessageBoxImage.Error
                        );
                        Sys.Message(
                            new WMessage()
                            {
                                Text = string.Format(
                                    ResourceHelper.Get(StringKey.UpdateDownloadFailedStatus),
                                    "Junction VIII",
                                    url
                                ),
                                LoggedException = e.Error,
                            }
                        );
                    }
                });

                Sys.Downloads.AddToDownloadQueue(download);
            }
            else
            {
                MessageDialogWindow.Show(
                    string.Format(
                        ResourceHelper.Get(StringKey.UpdateDownloadFailed),
                        "Junction VIII"
                    ),
                    ResourceHelper.Get(StringKey.Error),
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error
                );
            }
        }

        private void StartUpdate(string installerFullPath)
        {
            string fileName = Path.Combine(Sys.PathToTempFolder, "update.bat");

            System.IO.File.WriteAllText(
                fileName,
                $@"@echo off
@echo Waiting for Junction VIII to be closed, please wait...
@taskkill /IM ""Junction VIII.exe"" /F >NUL 2>NUL
@timeout /t 5 /nobreak >NUL 2>NUL
@echo ----------------------------------------------------
@echo Waiting for the update to take place, please wait...
@echo ATTENTION: The update may ask you to install .NET or VCREDIST dependencies.
@echo It is safe to continue with these dependencies if so prompted.
@start """" /wait /d ""{Sys._J8Folder}"" ""{installerFullPath}"" /SILENT /DIR=""{Sys._J8Folder}""
@echo ----------------------------------------------------
@echo Update completed. Restarting Junction VIII now...
@timeout /t 5 /nobreak >NUL 2>NUL
@start """" /d ""{Sys._J8Folder}"" ""{Sys._J8Exe}""
@del ""{installerFullPath}""
@del ""{fileName}""
"
            );

            try
            {
                // Execute temp batch script with admin privileges
                ProcessStartInfo startInfo = new ProcessStartInfo(fileName)
                {
                    CreateNoWindow = false,
                    UseShellExecute = true,
                    Verb = FileUtils.IsLocatedInSystemFolders(fileName) ? "runas" : "",
                };

                // Launch process, wait and then save exit code
                using (Process temp = Process.Start(startInfo))
                {
                    temp.WaitForExit();
                }
            }
            catch (Exception e)
            {
                MessageDialogWindow.Show(
                    ResourceHelper.Get(StringKey.AppUpdateRunFailed),
                    ResourceHelper.Get(StringKey.Error),
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error
                );
                Sys.Message(
                    new WMessage()
                    {
                        Text = ResourceHelper.Get(StringKey.AppUpdateRunFailed),
                        LoggedException = e,
                    }
                );
            }
        }
    }
}
