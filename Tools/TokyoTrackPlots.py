"""Proof sheets for the measured Tokyo geometry. Run after TokyoTrackChecks.py.

A machine with Matplotlib and a Chinese sans font is needed for the two
figures only. The Player and the field generator do not depend on either.
"""
from pathlib import Path
import json
import sys
import warnings

import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib import font_manager
from matplotlib.collections import LineCollection
from matplotlib.patches import PathPatch
from matplotlib.path import Path as MPath
import numpy as np
import shapely as sh

from TokyoTrackSurvey import Surface, tri

INK, MUTED, PAPER = '#102d38', '#50676e', '#fcfbf6'
GREEN, CLAY, BLUE = '#057859', '#984713', '#0049ba'
LIGHT = ['#c3e4bf','#e4edd2','#f0d3ad']
GRID = '#d9dedc'


def style():
    fonts = {f.name for f in font_manager.fontManager.ttflist}
    for font in ('Microsoft YaHei','Noto Sans CJK SC','Source Han Sans CN','PingFang SC','SimHei'):
        if font in fonts:
            plt.rcParams['font.family'] = font
            break
    else:
        warnings.warn('No Chinese font found. Install Noto Sans CJK SC for the charts.')
    plt.rcParams.update({'figure.facecolor':PAPER,'axes.facecolor':PAPER,
                         'text.color':INK,'axes.labelcolor':MUTED,
                         'axes.unicode_minus':False,'font.size':12})


def read(qa,name):
    return np.genfromtxt(qa/(name+'.csv'),names=True,dtype=None,encoding='utf8',delimiter=',')


def backgrounds(ax, tracks):
    for p,c in zip(tracks,LIGHT):
        geom = sh.orient_polygons(p)
        rings = [geom.exterior, *geom.interiors]
        shape = MPath.make_compound_path(*(MPath(np.array(r.coords),closed=True) for r in rings))
        ax.add_patch(PathPatch(shape,facecolor=c,edgecolor='#9bac9c',lw=.35))
    ax.axis('off')
    ax.set_aspect('equal')


def header(fig,title,subtitle):
    fig.text(.046,.94,title,fontsize=25,weight='bold')
    fig.text(.046,.905,subtitle,fontsize=12,color=MUTED)
    fig.text(.954,.95,'TOKYO   /   10006',fontsize=15,color=GREEN,weight='bold',ha='right')
    fig.text(.954,.914,'本机 TW 场地网格    ·    单位  m',fontsize=11,color=MUTED,ha='right')
    fig.add_artist(plt.Line2D([.046,.954],[.886,.886],lw=1.1,color=INK))


def arrow(ax,p,q,colour):
    ax.annotate('',xy=q,xytext=p,arrowprops=dict(arrowstyle='-|>',lw=1.7,
                shrinkA=0,shrinkB=0,color=colour,mutation_scale=15))


def general(qa,tracks):
    survey = json.loads((qa/'survey.json').read_text(encoding='utf8'))
    data = read(qa,'profiles')
    fig = plt.figure(figsize=(15,11))
    header(fig,'府中  /  赛道平面与纵断面','左回。按原生内栏顶梁中心线向外偏移 1.00 m，沿原地面取高，起终点对齐终点标。')
    ax = fig.add_axes([.026,.326,.948,.546])
    backgrounds(ax,tracks)
    ax.set_xlim(523,-512)
    ax.set_ylim(257,-226)
    ax.plot([484,384],[234,234],lw=1.5,c=INK,marker='|')
    ax.text(434,225,'100 m',ha='center',fontsize=10)
    # Actual obstacle centres, not the decorative horizontal cap vertices.
    jumps = read(qa.parent/'Park','jumps')
    for j in jumps:
        d = np.array([-j['dz'],j['dx']])*8.785
        p = np.array([j['x'],j['z']])
        ax.plot(*np.stack([p-d,p+d]).T,c='#557249',lw=2)
    ax.text(0,-61,'一周长度     /     参考线与 JRA 公布数值',ha='center',fontsize=12,color=MUTED)
    for z,caption in [(-28,'草地 A 道'),(4,'砂地')]:
        ax.text(130,z,caption,fontsize=15,weight='bold',color=GREEN if z<0 else CLAY)
    for x,z,t in [(-255,72,'第一弯'),(-266,-75,'第二弯'),(304,-77,'第三弯'),(310,85,'第四弯')]:
        ax.text(x,z,t,ha='center',va='center',color=MUTED,fontsize=11)
    ax.text(0,47,'浅绿环为障碍场，深色短线为八处障碍。',ha='center',fontsize=11,color=MUTED)
    ax.text(0,71,'平面图旋转 180° 展示，+X 向左，+Z 向下。',ha='center',fontsize=10,color=MUTED)
    chart = fig.add_axes([.088,.104,.862,.174])
    chart.set_xlim(2100,0)
    chart.set_ylim(-2.65,.22)
    chart.set_yticks([0,-.5,-1,-1.5,-2,-2.5])
    chart.set_xticks([2000,1800,1600,1400,1200,1000,800,600,460,300,150,0])
    chart.grid(color=GRID,lw=.6)
    chart.tick_params(colors=MUTED,labelsize=10,length=0,pad=8)
    chart.set_ylabel('相对终点高程  /  m',labelpad=10)
    for edge in chart.spines.values():
        edge.set_visible(False)
    chart.axvspan(460,300,fc='#dfeee3',zorder=0)
    fig.text(.046,.301,'沿线高程',fontsize=16,weight='bold')
    fig.text(.95,.301,'横轴为距终点的参考线剩余长度  /  m',fontsize=11,ha='right',color=MUTED)
    for kind,c,z,reported in [('turf',GREEN,-28,2083.1),('dirt',CLAY,4,1899.)]:
        f = data[data['run']==kind]
        ref = survey[kind]
        length = ref['reference_1m']
        xz = np.c_[f['x'],f['z']]
        ring = np.vstack([xz,xz[0]])
        s = f['s_axis_plus_1m']
        ax.plot(*ring.T,color=c,lw=1.6)
        ax.text(24,z,f'{length:,.2f}   /   {reported:,.1f}',fontsize=15,color=c,weight='bold')
        for st in [115.,391.,.41*length,.655*length,length-195.]:
            p = xz[np.argmin(abs(s-st))]
            q = xz[np.argmin(abs(s-(st+18.)))]
            arrow(ax,p,q,c)
        height = np.r_[f['y'],f['y'][0]]
        chart.plot(length-np.r_[s,length],height,c=c,lw=2.6 if kind=='turf' else 1.9,
                   linestyle='-' if kind=='turf' else (0,(5,2)))
        if kind=='turf':
            g = ref['reference_to_goal_y']
            chart.scatter([460,300],g[1:3],s=46,c=c,zorder=4,edgecolors=PAPER)
            chart.annotate(f'草地上升 {g[2]-g[1]:.2f} m',xy=(391,-1.15),xytext=(810,-.38),
                           fontsize=12,weight='bold',color=c,arrowprops=dict(arrowstyle='-',color=c))
        ax.scatter(*xz[0],s=40,fc=c,ec=PAPER,lw=1,zorder=5)
    ax.plot([-216.13,-217.31,-218.4],[152.04,180.47,218],lw=.85,c=INK)
    ax.text(-218.4,240,'终点',ha='center',fontsize=12,weight='bold')
    fig.text(.046,.038,'资料    JRA 东京竞马场赛道介绍与 2025 年春季养护公告。图中线形来自游戏网格，栏杆开口仅在量距时直连。',fontsize=10,color=MUTED)
    fig.savefig(qa/'track-profile.png',dpi=165)
    plt.close(fig)


def transitions(raw,qa,tracks):
    checks = json.loads((qa/'checks.json').read_text(encoding='utf8'))['branches']
    paths = read(qa,'branches')
    groups = {}
    fixed = [f'fence0{i}_H' for i in range(1,9)]
    posts = [f'rachi_0{i}_001' for i in range(1,9)]
    bars = [f'rachi_0{i}_H' for i in range(3,9)]
    for n in fixed+posts+bars:
        t = tri(raw,n)[:,:,[0,2]]
        t = t[(t[:,:,0].min(1)<-70)&(t[:,:,0].max(1)>-500)]
        # Project original sides without closing a diagonal through an opening.
        groups[n] = np.concatenate([t,t[:,:1]],axis=1)
    fig = plt.figure(figsize=(15,12.8))
    header(fig,'府中  /  起跑合流与活动栏','按网格还原四条起跑支线。蓝线从圆点出发，紫红线为各方案收起的活动栏，深灰为保留的栏杆。')
    for index,(key,info) in enumerate(checks.items()):
        x = .046+.466*(index%2)
        y = .478-.410*(index//2)
        f = paths[paths['run']==key]
        ax = fig.add_axes([x,y,.442,.313])
        backgrounds(ax,tracks)
        ax.set_xlim(-72,-503)
        ax.set_ylim(154 if index==0 else 37 if index==1 else 1,-228)
        for n,segments in groups.items():
            off = n.startswith('rachi') and int(n[6:8]) in info['stowed']
            ax.add_collection(LineCollection(segments,linewidths=1.4 if off else .56,
                              colors='#ba3766' if off else '#5d6a6b',zorder=3 if off else 2))
        p = np.c_[f['x'],f['z']]
        ax.plot(*p.T,color=PAPER,lw=4.5,zorder=4)
        ax.plot(*p.T,color=BLUE,lw=2.15,zorder=5)
        ax.scatter(*p[0],s=65,fc=BLUE,ec=PAPER,zorder=6)
        m = len(p)//2
        for a,b in [(m-2,m),(-3,-1)]:
            ax.annotate('',xy=p[b],xytext=p[a],zorder=6,arrowprops=dict(arrowstyle='-|>',lw=2,
                        color=BLUE,mutation_scale=15,shrinkA=0,shrinkB=0))
        stow = ' / '.join(f'{j:02}' for j in info['stowed'])
        title = ('草地' if key.startswith('turf') else '砂地')+'  '+key[-4:]+' m'
        fig.text(x,y+.353,title,weight='bold',fontsize=16)
        fig.text(x+.44,y+.353,'收起  '+stow,weight='bold',fontsize=12,ha='right',color='#aa2953')
        fig.text(x,y+.326,f'校验 {info["length_m"]:.1f} m     ·     最小平面净距 {info["min_active_clearance_m"]:.2f} m',color=MUTED,fontsize=11)
        ax.set_anchor('N')
    fig.text(.046,.066,'砂地 1600 m 的起跑段经过草地，在接近直道时跨过短铺装接缝进入砂地。',fontsize=11,weight='bold')
    fig.text(.046,.039,'数字为 rachi 组号。净距从折线量至已启用栏网格的投影边，未扣除角色半径。分图按各支线裁剪，活动栏方案为根据原模型推断的通行设置。',fontsize=10,color=MUTED)
    fig.savefig(qa/'track-branches.png',dpi=160)
    plt.close(fig)


def main(raw,qa):
    style()
    turf,dirt = Surface(raw,'turf'),Surface(raw,'dirt')
    tracks = [turf.islands[0],turf.islands[1],dirt.islands[0]]
    general(qa,tracks)
    transitions(raw,qa,tracks)


if __name__ == '__main__':
    if len(sys.argv)!=3:
        sys.exit(__doc__)
    main(*(Path(p) for p in sys.argv[1:]))
