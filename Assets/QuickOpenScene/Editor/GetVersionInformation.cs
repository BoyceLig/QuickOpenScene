using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace QuickOpenScene
{
    public class GetVersionInformation : Config
    {
        public void GetJson(bool displayUpdateMessage = false)
        {
            StartBackgroundTask(StartRequest(URL.githubLatestAPI, response =>
            {
                string text = response.downloadHandler != null ? response.downloadHandler.text : string.Empty;
                GithubJsonData temp;
                try
                {
                    temp = JsonUtility.FromJson<GithubJsonData>(text);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("QuickOpenScene 版本信息解析失败: " + ex.Message);
                    return;
                }

                if (temp == null || string.IsNullOrEmpty(temp.tag_name) || temp.assets == null ||
                    temp.assets.Length == 0 || string.IsNullOrEmpty(temp.assets[0].browser_download_url))
                {
                    Debug.LogWarning("QuickOpenScene 版本信息格式异常，已跳过本次更新");
                    return;
                }

                LatestVersion = temp.tag_name;
                LatestDownloadURL = temp.assets[0].browser_download_url;
                VersionIsDown = true;
                UpdateTime = DateTime.Now;
                if (displayUpdateMessage)
                {
                    Debug.Log($"检查完成，当前版本：{currVersion} ,最新版本：{LatestVersion} ，{(NeedUpdate ? "需要更新,可自行选择更新。" : "不需要更新。")}");
                }
            }));
        }

        public void GetOnlineLog()
        {
            StartBackgroundTask(StartRequest(URL.githubChangeLog, response =>
            {
                ChangeLogIsDown = true;
                LogText = response.downloadHandler != null ? response.downloadHandler.text : string.Empty;
            }));
        }

        IEnumerator StartRequest(string url, Action<UnityWebRequest> action = null)
        {
            UnityWebRequest request = null;
            try
            {
                request = UnityWebRequest.Get(new Uri(url));
                yield return request.SendWebRequest();

                // 这里的迭代器由 EditorApplication.update 手动驱动，
                // SendWebRequest 的 YieldInstruction 不会被 Unity 自动等待。
                while (!request.isDone)
                {
                    yield return null;
                }

                if (request.result == UnityWebRequest.Result.ProtocolError ||
                    request.result == UnityWebRequest.Result.ConnectionError)
                {
                    Debug.LogWarning("QuickOpenScene 网络请求失败: " + request.error);
                    yield break;
                }

                if (action != null)
                {
                    action(request);
                }
            }
            finally
            {
                if (request != null) request.Dispose();
            }
        }

        public static void StartBackgroundTask(IEnumerator update, Action end = null)
        {
            EditorApplication.CallbackFunction closureCallback = null;

            closureCallback = () =>
            {
                try
                {
                    if (!update.MoveNext())
                    {
                        if (end != null)
                        {
                            end();
                        }
                        EditorApplication.update -= closureCallback;
                    }
                }
                catch (Exception ex)
                {
                    if (end != null)
                    {
                        end();
                    }
                    Debug.LogException(ex);
                    EditorApplication.update -= closureCallback;
                }
            };
            EditorApplication.update += closureCallback;
        }

        public string UnixToDateTime(long unixTimeStamp)
        {
            DateTime startTime = TimeZoneInfo.ConvertTime(new DateTime(1970, 1, 1), TimeZoneInfo.FindSystemTimeZoneById("China Standard Time")); // 当地时区
            DateTime dt = startTime.AddSeconds(unixTimeStamp);
            return dt.ToString("HH:mm:ss");
        }
    }
}
