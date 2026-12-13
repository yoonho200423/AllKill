using System;
using System.Threading;
using UnityEngine;

/// <summary>One linked-channel, lookahead gain stage on the existing listener. No sample clipping or source edits.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(AudioListener))]
public sealed class MasterOutputLimiter : MonoBehaviour
{
    [Range(.5f, .99f), Tooltip("Linear sample ceiling. 0.89 leaves just over 1 dB of headroom.")]
    public float ceiling = .89f;
    [Range(1, 20)] public float lookaheadMs = 5;
    [Range(20, 500)] public float releaseMs = 80;
    [NonSerialized] public bool bypassForVerification;
    LookaheadGainStage processor;
    int resetRequest, seenReset, meterVersion;
    Meter readings;
    [Serializable]
    public struct Meter
    {
        public long samples, inputOverOne, outputOverOne, outputOverCeiling, reducedFrames;
        public double inputSquares, outputSquares;
        public float inputPeak, outputPeak, minimumGain, maximumGainStep;
    }
    void OnEnable(){Configure();AudioSettings.OnAudioConfigurationChanged+=OnConfigurationChanged;}
    void OnDisable(){AudioSettings.OnAudioConfigurationChanged-=OnConfigurationChanged;}
    void OnConfigurationChanged(bool deviceWasChanged){Configure();}
    void Configure()
    {
        // Allocate only on the main thread. Audio callback owns the published instance.
        var next=new LookaheadGainStage(AudioSettings.outputSampleRate, Mathf.Clamp(lookaheadMs,1,20), Mathf.Clamp(releaseMs,20,500), Mathf.Clamp(ceiling,.5f,.99f));
        Interlocked.Exchange(ref processor,next);ResetMeters();
    }
    public void ResetMeters(){Interlocked.Increment(ref resetRequest);}
    public Meter ReadMeters()
    {
        // No lock or allocation on the audio thread; readers retry if a block is being published.
        while(true){int before=Volatile.Read(ref meterVersion);if((before&1)!=0)continue;var value=readings;Thread.MemoryBarrier();if(before==Volatile.Read(ref meterVersion))return value;}
    }
    void OnAudioFilterRead(float[] data,int channels)
    {
        var state=Volatile.Read(ref processor);if(state==null||channels<1||channels>8)return;
        var m=readings;int request=Volatile.Read(ref resetRequest);
        if(request!=seenReset){m=new Meter{minimumGain=1};seenReset=request;}
        state.Process(data,channels,bypassForVerification,ref m);
        Interlocked.Increment(ref meterVersion);readings=m;Interlocked.Increment(ref meterVersion);
    }

    /// <summary>Pure DSP, also exercised independently with impulses and abrupt peaks by verification.</summary>
    public sealed class LookaheadGainStage
    {
        readonly int delay, window;readonly float limit;readonly double release;
        readonly float[] audio, maxima;readonly long[] indices;readonly double[] gains;
        int audioPosition,gainPosition,head,tail,count,lastChannels;
        long frame;double envelope=1,gainSum;float previousGain=1;
        public int DelayFrames => delay;
        public LookaheadGainStage(int rate,float lookahead,float recovery,float ceiling)
        {
            delay=Math.Max(1,(int)Math.Ceiling(rate*lookahead*.001));window=delay+1;limit=ceiling;
            release=Math.Exp(-1/(rate*recovery*.001));audio=new float[delay*8];
            maxima=new float[window+1];indices=new long[window+1];gains=new double[window];
            for(int i=0;i<window;i++)gains[i]=1;gainSum=window;
        }
        public void Process(float[] data,int channels,bool bypass,ref Meter meter)
        {
            if(lastChannels!=0&&lastChannels!=channels){Array.Clear(audio,0,audio.Length);head=tail=count=audioPosition=gainPosition=0;frame=0;envelope=1;previousGain=1;gainSum=window;for(int i=0;i<window;i++)gains[i]=1;}
            lastChannels=channels;
            for(int offset=0;offset<data.Length;offset+=channels,frame++)
            {
                float peak=0;for(int c=0;c<channels;c++)peak=Math.Max(peak,Math.Abs(data[offset+c]));
                while(count>0&&indices[head]<frame-delay){head=(head+1)%indices.Length;count--;}
                while(count>0){int back=(tail+indices.Length-1)%indices.Length;if(maxima[back]>peak)break;tail=back;count--;}
                maxima[tail]=peak;indices[tail]=frame;tail=(tail+1)%indices.Length;count++;
                double target=maxima[head]>limit?limit/maxima[head]:1;
                envelope=target<envelope?target:target+(envelope-target)*release;
                gainSum+=envelope-gains[gainPosition];gains[gainPosition]=envelope;gainPosition=(gainPosition+1)%window;
                float gain=(float)Math.Min(1,Math.Max(0,gainSum/window));
                meter.minimumGain=Math.Min(meter.minimumGain,bypass?1:gain);
                meter.maximumGainStep=Math.Max(meter.maximumGainStep,bypass?0:Math.Abs(gain-previousGain));previousGain=gain;
                if(!bypass&&gain<.9999f)meter.reducedFrames++;
                for(int c=0;c<channels;c++)
                {
                    float input=data[offset+c],delayed=audio[audioPosition*8+c];audio[audioPosition*8+c]=input;
                    // Every sample's required gain occurs in all windows averaged before it exits the delay.
                    // This guarantees the ceiling without flattening/clamping individual waveform samples.
                    float output=bypass?input:delayed*gain;data[offset+c]=output;
                    float a=Math.Abs(input),b=Math.Abs(output);meter.inputPeak=Math.Max(meter.inputPeak,a);meter.outputPeak=Math.Max(meter.outputPeak,b);
                    meter.inputSquares+=(double)input*input;meter.outputSquares+=(double)output*output;meter.samples++;
                    if(a>=1)meter.inputOverOne++;if(b>=1)meter.outputOverOne++;if(b>limit+.000001f)meter.outputOverCeiling++;
                }
                audioPosition=(audioPosition+1)%delay;
            }
        }
    }
}
