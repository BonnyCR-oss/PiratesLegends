using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Unity.Profiling;

// Short editor-only A/B captures; does not ship a per-frame monitor in the game.
public static class IslandPerformanceProbe
{
    static readonly string[] names={"Main Thread","CPU Main Thread Frame Time","GPU Frame Time","ClothScene.Update","ClothScene.SolverChunkJob","ClothManager.LateUpdate","MeshSkinning.Update","GC Allocated In Frame","Standard Draw Calls Count","SRP Batcher Draw Calls Count"};
    static readonly ProfilerCategory[] cats={ProfilerCategory.Internal,ProfilerCategory.Render,ProfilerCategory.Render,ProfilerCategory.Physics,ProfilerCategory.Physics,ProfilerCategory.Physics,ProfilerCategory.Render,ProfilerCategory.Memory,ProfilerCategory.Render,ProfilerCategory.Render};
    static List<double>[] samples;
    static readonly List<double> frames=new List<double>();
    static ProfilerRecorder[] recorders;
    static double started,duration;
    static int lastFrame;
    static string label;
    public static bool Running { get; private set; }
    public static void Start(string captureLabel,float seconds=6)
    {
        Stop();if(!Application.isPlaying)throw new InvalidOperationException("Use Play mode.");
        label=captureLabel;duration=seconds;started=EditorApplication.timeSinceStartup;lastFrame=-1;frames.Clear();
        recorders=new ProfilerRecorder[names.Length];samples=new List<double>[names.Length];
        for(int i=0;i<names.Length;i++){samples[i]=new List<double>();recorders[i]=ProfilerRecorder.StartNew(cats[i],names[i],1,ProfilerRecorderOptions.Default|ProfilerRecorderOptions.SumAllSamplesInFrame);}
        Running=true;EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        if(!Application.isPlaying){Stop();return;}
        double elapsed=EditorApplication.timeSinceStartup-started;
        if(Time.frameCount!=lastFrame)
        {
            lastFrame=Time.frameCount;
            if(elapsed>1.5)
            {
                frames.Add(Time.unscaledDeltaTime*1000.0);
                for(int i=0;i<recorders.Length;i++)if(recorders[i].Valid)samples[i].Add(recorders[i].LastValue);
            }
        }
        if(elapsed>=duration+1.5)Finish();
    }
    static double P(List<double> v,double q){if(v.Count==0)return 0;var a=v.OrderBy(x=>x).ToArray();return a[(int)Math.Min(a.Length-1,Math.Floor(q*(a.Length-1)))];}
    static void Finish()
    {
        var lines=new List<string>();lines.Add("capture="+label);lines.Add("frames="+frames.Count);lines.Add("frame_ms_median="+P(frames,.5).ToString("F3",System.Globalization.CultureInfo.InvariantCulture));lines.Add("frame_ms_p95="+P(frames,.95).ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
        for(int i=0;i<names.Length;i++)lines.Add(names[i]+" median="+P(samples[i],.5).ToString("F0",System.Globalization.CultureInfo.InvariantCulture)+" p95="+P(samples[i],.95).ToString("F0",System.Globalization.CultureInfo.InvariantCulture));
        System.IO.Directory.CreateDirectory("ArtSource/IslandPerformance");System.IO.File.WriteAllLines("ArtSource/IslandPerformance/"+label+".txt",lines);Stop();
    }
    public static void Stop(){EditorApplication.update-=Tick;if(recorders!=null)foreach(var r in recorders)r.Dispose();recorders=null;Running=false;}
}
