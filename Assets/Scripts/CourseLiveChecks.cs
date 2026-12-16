using System.Collections;
using System.Linq;
using UnityEngine;
using Gallop.Live;

public sealed partial class CourseScene
{
    static bool liveCheckStarted;

    static IEnumerator CheckLive(string song)
    {
        AudioListener.volume = 0;
        yield return new WaitForSecondsRealtime(1);
        var ui = UmaViewerUI.Instance;
        var jukebox = Gallop.HomeJukeboxController.Instance;
        jukebox.SetupMusicAndPlay(1006, false);
        yield return new WaitForSecondsRealtime(1);
        bool music = jukebox.IsPlayingMusic && FindObjectsOfType<AudioSource>().Any(a => a.isPlaying && a.timeSamples > 0);
        Debug.Log($"[LiveCheck] jukebox 1006 short playback={music}");
        jukebox.StopMusic();
        var songButton = ui.LiveList.content.GetComponentsInChildren<UmaUIContainer>(true)
            .First(x => x.Name.TrimStart().StartsWith(song+" "));
        songButton.Button.onClick.Invoke();
        yield return null;
        int slots = ui.LiveSelectList.content.GetComponentsInChildren<LiveCharacterSelect>(true).Length;
        Debug.Log($"[LiveCheck] song={ui.CurrentLive.MusicId} slots={slots} mode={ui.LiveMode} stage={ui.isRequireStage}");
        ui.PlayLive();
        float deadline = Time.realtimeSinceStartup+105;
        while ((!Director.instance || Director.instance._liveCurrentTime < 2) && Time.realtimeSinceStartup < deadline)
            yield return null;
        var director = Director.instance;
        float start = director ? director._liveCurrentTime : 0;
        yield return new WaitForSecondsRealtime(1);
        int audio = FindObjectsOfType<AudioSource>().Count(a => a.isPlaying && a.timeSamples > 0);
        int meshes = FindObjectsOfType<SkinnedMeshRenderer>().Count(r=>r.enabled && r.sharedMesh);
        var scene = UmaSceneController.instance;
        bool playing = director && director._liveCurrentTime > start && start >= 2 && audio > 0 && meshes > 0 && !scene.LoadingProgressPanel.activeInHierarchy;
        if (playing)
        {
            var timeline = director._liveTimelineControl;
            int stands = timeline.transform.Find("CharacterStandPos").childCount;
            int actors = director.CharaContainerScript.Count;
            Debug.Log($"[LiveCheck] stands={stands} nodes={director.charaObjs.Count} actors={actors} animated={director.characterCount}");
            playing &= actors >= slots && actors == director.characterCount && actors == director.allowCount;
            // 1001 的 18 个站位曾被补成 20 人，额外两人和中心位重叠。
            if (song == "1001") playing &= stands == 18 && actors == stands;
        }
        Debug.Log($"[LiveCheck] song={song} time={start}->{director?._liveCurrentTime} audio={audio} meshes={meshes} busy={scene.LoadingProgressPanel.activeInHierarchy} playing={playing}");
        if (playing) yield return CapturePanel("live-"+song);
        if (playing && System.Environment.GetCommandLineArgs().Contains("-return-test"))
        {
            // Trigger the same end-of-song branch as natural playback.
            director._liveCurrentTime = director.totalTime;
            deadline = Time.realtimeSinceStartup + 40;
            while ((director || !UmaViewerUI.Instance || scene.CavansInstance ||
                    UmaViewerUI.Instance.LiveList.content.childCount == 0) && Time.realtimeSinceStartup < deadline)
                yield return null;
            bool returned = !director && UmaViewerUI.Instance && !scene.CavansInstance &&
                !scene.LoadingProgressPanel.activeInHierarchy && !UmaViewerUI.Instance.LiveTime &&
                UmaViewerUI.Instance.LiveList.content.childCount > 0;
            Debug.Log($"[LiveCheck] returned to song list={returned}");
            playing &= returned;
        }
        Application.Quit(playing && music ? 0 : 3);
    }
}
