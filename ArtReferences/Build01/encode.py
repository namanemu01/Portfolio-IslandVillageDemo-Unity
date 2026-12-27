"""Encode the Blender frames, stage labels and completion cue with FFmpeg."""
from pathlib import Path
import os,math,subprocess
folder=Path(os.environ['FRAME_DIR']).resolve()
labels=['铺设地台','搭建木架','安装墙板','铺盖茅草','布置门廊']
ass=r"""[Script Info]
ScriptType: v4.00+
PlayResX: 960
PlayResY: 540
[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: Info,Noto Serif CJK SC,31,&H00E8F6FF,&H00000000,&H00322410,&H80000000,-1,0,0,0,100,100,0,0,1,1,0,5,0,0,0,1
[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
"""
def stamp(f):
    return '0:00:%05.2f'%(f/24)
def event(start,end,body,layer=1):
    global ass
    ass+=f'Dialogue: {layer},{stamp(start)},{stamp(end)},Info,,0,0,0,,{body}\n'
def bar(a,c,x,y,w,h,color,layer):
    event(a,c,r'{\an7\bord0\pos(%d,%d)\1c&H%s&\p1}m 0 0 l %d 0 %d %d 0 %d'%(x,y,color,w,w,h,h),layer)
bar(0,192,28,438,228,74,'214030',0)
bar(0,192,44,494,196,4,'49685A',1)
timeline=[0]*12
for i,label in enumerate(labels):
    start=12+36*i
    event(start if i else 0,start+36,r'{\pos(142,466)}0%d   %s'%(i+1,label),2)
    for j in range(36):
        timeline.append(12*i+min(12,1+j//2))
        n=start+j
        bar(n,n+1,44,494,int(196*(i+min(1,(j+1)/24))/5)+1,4,'76CEFC',2)
timeline.extend([60]*48)
event(192,235,r'{\move(480,185,480,115)\fad(120,450)\bord3\fs39}床位 +1',3)
for j in range(18):
    a=math.tau*j/18
    dx=int(math.cos(a)*175);dy=int(math.sin(a)*117)
    event(192+j%4,221+j%6,r'{\move(%d,%d,%d,%d)\p1\bord0\1c&H80ECFF&\fad(60,430)}m 0 -9 l 2 -2 7 0 2 2 0 9 -2 2 -7 0 -2 -2'%(480+dx//2,240+dy//2,480+dx,240+dy),2)
(folder/'labels.ass').write_text(ass,encoding='utf8')
ff=['ffmpeg','-loglevel','error','-y']
cmd=ff+['-f','image2pipe','-framerate','24','-vcodec','bmp','-i','-','-vf',f'hqdn3d=2:2:3:3,ass={folder}/labels.ass','-c:v','libx264','-pix_fmt','yuv420p','-crf','17','-movflags','+faststart','construction.mp4']
with subprocess.Popen(cmd,stdin=subprocess.PIPE) as proc:
    for frame in timeline:
        proc.stdin.write((folder/f'{frame:03}.bmp').read_bytes())
    proc.stdin.close()
    if proc.wait():raise RuntimeError('FFmpeg failed')
subprocess.run(ff+['-i','construction.mp4','-vf',"select='eq(n,0)+eq(n,40)+eq(n,76)+eq(n,112)+eq(n,148)+eq(n,201)',scale=480:270,tile=2x3",'-frames:v','1','stages.jpg'],check=True)
