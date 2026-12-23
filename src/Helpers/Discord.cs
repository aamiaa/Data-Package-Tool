using Avalonia.Media.Imaging;
using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Helpers;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace Data_Package_Tool.Classes
{
    public static class Discord
    {
        public static List<Bitmap> DefaultAvatars = new List<Bitmap>(); // It's necessary to reuse the same images to save ram

        public static Dictionary<string, Bitmap> AttachmentsCache = new Dictionary<string, Bitmap>();

        public static string UserToken;
        public static string BotToken;
        public static void LaunchDiscordProtocol(string url)
        {
            string instance = Properties.Settings.Default.UseDiscordInstance;
            if (instance == "default")
            {
                Process.Start(new ProcessStartInfo {
                    FileName = $"discord://-/{url}",
                    UseShellExecute = true
                });
                return;
            }

            if (instance.StartsWith("web_"))
            {
                string hostname;
                switch (instance)
                {
                    case "web_stable":
                        hostname = "discord.com";
                        break;
                    case "web_ptb":
                        hostname = "ptb.discord.com";
                        break;
                    case "web_canary":
                        hostname = "canary.discord.com";
                        break;
                    default:
                        throw new Exception($"Invalid settings value: {instance}");
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = $"https://{hostname}/{url}",
                    UseShellExecute = true
                });
                return;
            }

            if (OperatingSystem.IsLinux())
            {
                Process.Start(instance == "stable" ? "discord" : $"discord-{instance}", $"--url -- \"discord://-/{url}\"");
                return;
            }

            string folderName;
            switch (instance)
            {
                case "stable":
                    folderName = "Discord";
                    break;
                case "ptb":
                    folderName = "DiscordPTB";
                    break;
                case "canary":
                    folderName = "DiscordCanary";
                    break;
                case "development":
                    folderName = "DiscordDevelopment";
                    break;
                case "phoenix":
                    folderName = "DiscordPhoenix";
                    break;
                default:
                    throw new Exception($"Invalid settings value: {instance}");
            }

            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), folderName);
            if (!Directory.Exists(path))
            {
                throw new Exception($"Couldn't find Discord folder path for {instance}");
            }

            /*
             * Electron app follows the path of ex. %localappdata%\DiscordCanary\app-1.0.1390\DiscordCanary.exe
             * Rust app follows the path of %localappdata%\DiscordPhoenix\app\Discord.exe
             */
            foreach (var folder in Directory.GetDirectories(path))
            {
                string currentFolderName = new DirectoryInfo(folder).Name;
                if(!currentFolderName.StartsWith("app")) { continue; }

                string[] exePaths =
                {
                    Path.Combine(folder, $"{folderName}.exe"),
                    Path.Combine(folder, "Discord.exe")
                };
                foreach (var exePath in exePaths)
                {
                    if (File.Exists(exePath))
                    {
                        Process.Start(exePath, $"--url -- \"discord://-/{url}\"");
                        return;
                    }
                }
            }

            throw new Exception("Couldn't find the Discord exe file");
        }

        public static DateTime SnowflakeToTimestap(string snowflake)
        {
            var ms = Int64.Parse(snowflake) >> 22;
            var timestamp = ms + 1420070400000;

            return DateTimeOffset.FromUnixTimeMilliseconds(timestamp).LocalDateTime;
        }

        public static string TimestampToSnowflake(DateTime timestamp)
        {
            long t = ((DateTimeOffset)timestamp).ToUnixTimeMilliseconds() - 1420070400000;
            return (t << 22).ToString();
        }

        public static bool ValidateToken(string token, string userId = null)
        {
            var parts = token.Split('.');

            if (parts.Length != 3) return false;

            var userIdPart = parts[0];
            int padding = userIdPart.Length % 4;
            if(padding != 0)
            {
                userIdPart += new string('=', 4 - padding);
            }
            try
            {
                var tokenUserId = Encoding.UTF8.GetString(Convert.FromBase64String(userIdPart));
                if(userId != null) return tokenUserId == userId;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static async Task<bool> DeleteMessageFlowAsync(DMessage message)
        {
            if (UserToken == null)
            {
                await Util.MsgBoxErr(Consts.MissingTokenError);
                return false;
            }
            if (!ValidateToken(UserToken, Main.DataPackage.User.Id))
            {
                await Util.MsgBoxErr(Consts.InvalidTokenError);
                return false;
            }

            await DHeaders.Init();

            var res = await DRequest.RequestAsync(HttpMethod.Delete, $"https://discord.com/api/v9/channels/{message.Channel.Id}/messages/{message.Id}", new Dictionary<string, string>
            {
                {"Authorization", UserToken}
            });

            switch (res.response.StatusCode)
            {
                case HttpStatusCode.NotFound:
                case HttpStatusCode.NoContent:
                    message.IsDeleted = true;

                    Properties.Settings.Default.DeletedMessageIDs.Add(message.Id);
                    Properties.Settings.Default.Save();
                    return true;
                default:
                    try
                    {
                        dynamic errorData = JObject.Parse(res.body);

                        string errorMsg = errorData.message;
                        int errorCode = errorData.code;
                        switch(errorCode)
                        {
                            case 50001:
                                await Util.MsgBoxErr("You don't have access to the channel of this message!");
                                break;
                            case 50083:
                                await Util.MsgBoxErr("This message is in an archived thread!");
                                break;
                            default:
                                await Util.MsgBoxErr($"Discord error ({errorCode}): {errorMsg}");
                                break;
                        }
                    } catch(JsonReaderException) // Non-json response = unknown error
                    {
                        await Util.MsgBoxErr($"Request error: {res.response.StatusCode}");
                    }
                    return false;
            }
        }

        public static async Task<bool> OpenDMFlowAsync(string userId, string expectedChannelId = null)
        {
            if(UserToken == null)
            {
                await Util.MsgBoxErr(Consts.MissingTokenError);
                return false;
            }
            if (!ValidateToken(UserToken, Main.DataPackage.User.Id))
            {
                await Util.MsgBoxErr(Consts.InvalidTokenError);
                return false;
            }

            await DHeaders.Init();

            var body = new Dictionary<string, string[]>
            {
                { "recipients", new string[] { userId } }
            };

            var response = await DRequest.RequestAsync(HttpMethod.Post, "https://discord.com/api/v9/users/@me/channels", new Dictionary<string, string>
            {
                {"Authorization", UserToken},
                {"X-Context-Properties", Convert.ToBase64String(Encoding.UTF8.GetBytes("{}"))}
            }, JsonConvert.SerializeObject(body), true);

            if (response.response.StatusCode == HttpStatusCode.OK)
            {
                string channelId = JsonConvert.DeserializeObject<dynamic>(response.body).id;
                if(expectedChannelId != null && expectedChannelId != channelId)
                {
#if DEBUG
                    var result = await Util.MsgBoxWarn($"Discord didn't open your selected dm. You can still attempt to reopen it by sending a message in it.\n\nExpected channel id: {expectedChannelId}\nReceived channel id: {channelId}\nResponse:\n{response.body}\n\nWould you like to send a message in your selected dm?", "Warning", MessageBoxButtons.YesNoCancel);
#else
                    var result = await Util.MsgBoxWarn("Discord didn't open your selected dm. You can still attempt to reopen it by sending a message in it.\n\nWould you like to send a message in your selected dm?", "Warning", MessageBoxButtons.YesNoCancel);
#endif
                    if (result == DialogResult.Yes)
                    {
                        string msg = await InputBox.Show("Enter message to send");
                        if (msg == "") return false;

                        var msgResponse = await DRequest.RequestAsync(HttpMethod.Post, $"https://discord.com/api/v9/channels/{expectedChannelId}/messages", new Dictionary<string, string>
                        {
                            {"Authorization", UserToken}
                        }, JsonConvert.SerializeObject(new Dictionary<string, dynamic>
                        {
                            {"content", msg},
                            {"flags", 0},
                            {"nonce", Discord.TimestampToSnowflake(DateTime.Now)},
                            {"tts", false}
                        }), true);

                        if(msgResponse.response.StatusCode != HttpStatusCode.OK)
                        {
                            await Util.MsgBoxErr($"Failed to send dm: {msgResponse.response.StatusCode} {msgResponse.body}");
                            return false;
                        }
                    }
                }
                return true;
            }
            else
            {
                await Util.MsgBoxErr($"Request error: {response.response.StatusCode} {response.body}");
                return false;
            }
        }

        public static async Task<bool> RefreshAttachmentsAsync(List<DAttachment> attachments)
        {
            if (BotToken == null)
            {
                return false;
            }
            if(!ValidateToken(BotToken))
            {
                await Util.MsgBoxErr(Consts.InvalidBotTokenError);
                return false;
            }
            if(ValidateToken(BotToken, Main.DataPackage.User.Id))
            {
                await Util.MsgBoxErr(Consts.WrongTokenType);
                return false;
            }

            int maxUrls = 50;
            try
            {
                for (int i = 0; i < attachments.Count; i += maxUrls)
                {
                    if (i > 0)
                    {
                        await Task.Delay(100);
                    }

                    var urls = attachments.Select(x => x.Url).Skip(i).Take(maxUrls).ToArray();
                    var body = new Dictionary<string, string[]>
                    {
                        { "attachment_urls", urls }
                    };

                    var res = await DRequest.RequestAsync(HttpMethod.Post, $"https://discord.com/api/v9/attachments/refresh-urls", new Dictionary<string, string>
                    {
                        {"Authorization", $"Bot {Discord.BotToken}"}
                    }, JsonConvert.SerializeObject(body), false);

                    if (res.response.StatusCode == HttpStatusCode.OK)
                    {
                        dynamic data = JObject.Parse(res.body);
                        JArray refreshedUrls = data.refreshed_urls;

                        foreach (var urlData in refreshedUrls)
                        {
                            attachments.ToList().Find(x => x.Url == (string)urlData["original"]).UpdateUrl((string)urlData["refreshed"]);
                        }
                    }
                    else
                    {
                        await Util.MsgBoxErr($"Failed to refresh attachments: status code {res.response.StatusCode} - {res.body}");
                        return false;
                    }
                }
            } catch(Exception ex)
            {
                await Util.MsgBoxErr($"Failed to refresh attachments: {ex}");
                return false;
            }

            return true;
        }
    }
}
