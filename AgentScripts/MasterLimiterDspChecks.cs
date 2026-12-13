using System;
using System.IO;
using System.Collections.Generic;
public static class MasterLimiterDspChecks
{
    public static string Run(){
        var rows=new List<string>();
        foreach(int rate in new[]{44100,48000,96000})foreach(int channels in new[]{1,2,8}){
            var dsp=new MasterOutputLimiter.LookaheadGainStage(rate,5,80,.89f);int frames=rate;var data=new float[frames*channels];
            for(int n=0;n<frames;n++)for(int c=0;c<channels;c++)data[n*channels+c]=.3f*(float)Math.Sin(n*.071+c);
            var original=(float[])data.Clone();var m=new MasterOutputLimiter.Meter{minimumGain=1};dsp.Process(data,channels,false,ref m);
            bool exact=true;for(int n=dsp.DelayFrames;n<frames;n++)for(int c=0;c<channels;c++)if(data[n*channels+c]!=original[(n-dsp.DelayFrames)*channels+c])exact=false;
            rows.Add((exact?"PASS ":"FAIL ")+"Below threshold bit-identical apart from lookahead "+rate+"Hz "+channels+"ch");
            var random=new Random(41);for(int i=0;i<data.Length;i++)data[i]=(float)((random.NextDouble()*2-1)*(i%(rate/10)<100?20:2));
            m=new MasterOutputLimiter.Meter{minimumGain=1};dsp.Process(data,channels,false,ref m);
            rows.Add((m.outputOverCeiling==0&&m.outputOverOne==0?"PASS ":"FAIL ")+"Abrupt peak/noise ceiling "+rate+"Hz "+channels+"ch peak="+m.outputPeak+" over="+m.outputOverCeiling);
        }
        var sine=new float[48000*2];for(int n=0;n<48000;n++)sine[n*2]=sine[n*2+1]=1.2f*(float)Math.Sin(2*Math.PI*1000*n/48000);
        var stage=new MasterOutputLimiter.LookaheadGainStage(48000,5,80,.89f);var meter=new MasterOutputLimiter.Meter{minimumGain=1};stage.Process(sine,2,false,ref meter);
        int plateaus=0;for(int i=4800;i<sine.Length-2;i+=2)if(Math.Abs(sine[i])>.1&&sine[i]==sine[i+2])plateaus++;
        rows.Add((plateaus==0&&meter.outputOverCeiling==0?"PASS ":"FAIL ")+"Sustained overloaded sine remains curved, no flat clipped samples; plateaus="+plateaus+" peak="+meter.outputPeak);
        File.WriteAllLines("MixOutputEvidence/DspChecks.txt",rows);return string.Join("\n",rows);
    }
}
