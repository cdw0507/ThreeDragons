using System;
using System.Collections;
using System.IO;
using ThreeDragons.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace ThreeDragons.Data
{
    /// <summary>
    /// Assets/Data/officers.json, cities.json 로더.
    ///
    /// 데이터 파일은 저장소에서 Assets/Data에 그대로 둡니다(단일 원본).
    /// - 에디터: Application.dataPath/Data/... 를 직접 읽습니다.
    /// - 빌드: Assets/Editor/DataBuildPreprocessor가 빌드 직전에
    ///   Assets/StreamingAssets/Data/ 로 복사하고, 런타임은 그쪽을 읽습니다.
    ///   (Android에서는 StreamingAssets를 파일 경로로 못 읽으므로 UnityWebRequest 사용)
    /// </summary>
    public static class GameDataLoader
    {
        public static IEnumerator LoadAll(Action<GameData> onLoaded, Action<string> onError, Action<int,string> progress=null)
        {
            string officersJson = null;
            string citiesJson = null;
            string scenariosJson = null;
            string skillsJson = null;
            string eventsJson = null;
            string error = null;

            yield return LoadText("officers.json", t => officersJson = t, e => error = e);
            if (error == null){
                progress?.Invoke(10,L.IsEnglish?"Loading cities":"도시 불러오는 중");
                yield return LoadText("cities.json", t => citiesJson = t, e => error = e);
            }
            if (error == null){
                progress?.Invoke(17,L.IsEnglish?"Loading scenarios":"시나리오 불러오는 중");
                yield return LoadText("scenarios.json", t => scenariosJson = t, e => error = e);
            }
            if (error == null){
                progress?.Invoke(24,L.IsEnglish?"Loading skills":"특기 불러오는 중");
                yield return LoadText("skills.json", t => skillsJson = t, e => error = e);
            }
            if (error == null){
                progress?.Invoke(31,L.IsEnglish?"Loading events":"사건 불러오는 중");
                yield return LoadText("events.json", t => eventsJson = t, e => error = e);
            }

            if (error != null)
            {
                if (onError != null) onError(error);
                yield break;
            }

            if(progress!=null){
                progress(40,L.IsEnglish?"Indexing data":"게임 데이터 정리 중");
                yield return null;
            }
            GameData data = new GameData();
            try
            {
                OfficerFile officerFile = JsonUtility.FromJson<OfficerFile>(officersJson);
                CityFile cityFile = JsonUtility.FromJson<CityFile>(citiesJson);
                ScenarioFile scenarioFile = JsonUtility.FromJson<ScenarioFile>(scenariosJson);
                SkillFile skillFile = JsonUtility.FromJson<SkillFile>(skillsJson);
                EventFile eventFile = JsonUtility.FromJson<EventFile>(eventsJson);
                if (eventFile != null && eventFile.events != null)
                    data.Events = eventFile.events;
                if (skillFile != null)
                {
                    if (skillFile.skills != null) data.Skills = skillFile.skills;
                    data.SkillGenericRule = skillFile.generic_rule;
                    if (skillFile.assignments != null)
                        foreach (SkillAssignment a in skillFile.assignments)
                            if (a != null && !string.IsNullOrEmpty(a.officer_id) &&
                                !string.IsNullOrEmpty(a.skill_id))
                                data.SkillIdByOfficer[a.officer_id] = a.skill_id;
                }
                if (scenarioFile != null && scenarioFile.scenarios != null)
                    data.Scenarios = scenarioFile.scenarios;
                if (officerFile != null && officerFile.officers != null)
                    data.Officers = officerFile.officers;
                if (cityFile != null)
                {
                    if (cityFile.cities != null) data.Cities = cityFile.cities;
                    if (cityFile.provinces != null) data.Provinces = cityFile.provinces;
                }
                data.BuildIndexes();
                if (data.Officers.Count == 0 || data.Cities.Count == 0 ||
                    data.Scenarios.Count == 0)
                {
                    if (onError != null)
                        onError(L.F("data_parse_failed",
                            "officers/cities/scenarios empty"));
                    yield break;
                }
            }
            catch (Exception ex)
            {
                if (onError != null) onError(L.F("data_parse_failed", ex.Message));
                yield break;
            }

            Debug.Log("[ThreeDragons] 데이터 로드 완료: 장수 " + data.Officers.Count +
                      "명, 도시 " + data.Cities.Count + "개, 주 " + data.Provinces.Count + "개, 시나리오 " + data.Scenarios.Count + "개, 이벤트 " + data.Events.Count + "개");
            if (onLoaded != null) onLoaded(data);
        }

        private static string UrlFor(string fileName)
        {
#if UNITY_EDITOR
            return "file://" + Application.dataPath + "/Data/" + fileName;
#else
            return Application.streamingAssetsPath + "/Data/" + fileName;
#endif
        }

        private static IEnumerator LoadText(string fileName, Action<string> onOk, Action<string> onError)
        {
#if UNITY_EDITOR
            // 에디터에서는 파일 경로를 직접 읽습니다.
            // (프로젝트 경로에 공백/한글/# 등이 있어도 file:// URL 문제가 없음)
            string editorPath = Path.Combine(Application.dataPath, "Data", fileName);
            try
            {
                onOk(File.ReadAllText(editorPath));
            }
            catch (Exception ex)
            {
                onError(L.F("data_file_failed", fileName, editorPath, ex.Message));
            }
            yield break;
#else
            string url = UrlFor(fileName);
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();
#if UNITY_2020_1_OR_NEWER
                bool failed = req.result != UnityWebRequest.Result.Success;
#else
                bool failed = req.isNetworkError || req.isHttpError;
#endif
                if (failed)
                {
                    onError(L.F("data_file_failed", fileName, url, req.error));
                }
                else
                {
                    onOk(req.downloadHandler.text);
                }
            }
#endif
        }
    }
}
