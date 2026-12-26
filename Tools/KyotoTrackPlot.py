"""Evidence plate for the Kyoto 10008 measured running lines at 2560 x 1440.
    py -B Tools/KyotoTrackPlot.py D:/.../Kyoto-20261226
"""
from pathlib import Path
import csv
import json
import sys
import numpy as np
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.lines import Line2D
from matplotlib.font_manager import FontProperties
from KyotoTrackSurvey import Surface

qa = Path(sys.argv[1])
track = qa/'Track'
report = json.loads((track/'survey.json').read_text(encoding='utf8'))
paper = '#f6f5f1'
ink, secondary, light = '#132d37','#4d666e','#c9d2cf'
colours = {'turf-inner':'#087a5c','turf-outer':'#1458ad','dirt':'#b2561f'}
labels = {'turf-inner':'草地内圈','turf-outer':'草地外圈','dirt':'砂地'}
family = 'Microsoft YaHei'
plt.rcParams.update({'font.family':family,'axes.unicode_minus':False})
fig = plt.figure(figsize=(16,9),dpi=160,facecolor=paper)

def label(x,y,s,size=10,c=ink,bold=False,align='left'):
    fig.text(x,y,s,fontsize=size,color=c,weight='bold' if bold else 'normal',
             ha=align,va='center',fontfamily=family)

def rule(x1,x2,y,c=light,width=.7):
    fig.add_artist(Line2D((x1,x2),(y,y),transform=fig.transFigure,c=c,lw=width))

def table(path):
    with path.open(encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f))

def series(rows,name,fields):
    return np.array([[float(r[k]) for k in fields.split()] for r in rows if r['run']==name])

profiles = table(track/'profiles.csv')
starts = table(track/'starts.csv')
label(.045,.955,'KYOTO     /     10008      +      YODO',10,'#087a5c',True)
label(.045,.896,'京都竞马场   ·   淀之坂与双回路',24,ink,True)
label(.954,.95,'2025  秋季    /    A 道',11,ink,True,'right')
label(.954,.902,'Unity 场地测线   ·   改建后 JRA 尺度对照',11,secondary,False,'right')
rule(.045,.955,.851,ink,1.)
ax = fig.add_axes([.036,.334,.67,.502],facecolor=paper)
ax.set_aspect('equal')
ax.set_xlim(-560,605)
ax.set_ylim(-252,248)
ax.axis('off')
for kind,fill in [('turf','#cfe2cf'),('dirt','#ebdbc8')]:
    sheets = Surface(qa/'Survey',kind).islands
    for j,polygon in enumerate(sheets):
        colour = fill if j==0 else '#e3eade'
        x,y = polygon.exterior.xy
        ax.fill(-np.asarray(x),-np.asarray(y),facecolor=colour,lw=0)
        for hole in polygon.interiors:
            x,y = hole.xy
            ax.fill(-np.asarray(x),-np.asarray(y),facecolor=paper,lw=0)
for name in ('turf1800-outer','turf2400-outer','dirt1400'):
    v = -series(starts,name,'x z')
    ax.plot(*v.T,color=secondary,lw=1.05,ls=(0,(3.5,2.4)))
    ax.scatter(*v[0],color=secondary,s=14,zorder=5)
for name,colour in colours.items():
    v = -series(profiles,name,'x z')
    if name=='turf-outer':
        ax.plot(*v.T,color=colour,lw=1.85,ls=(0,(4.,4.)))
    else:
        ax.plot(*v.T,color=colour,lw=1.6)
    if name!='turf-outer':
        for q in (84,475,904,1380):
            ix=int(2*q)
            ax.annotate('',v[ix+24],v[ix],arrowprops=dict(arrowstyle='-|>',color=colour,lw=1.3,mutation_scale=13))
ax.plot([-20,-26],[-71,-143],lw=1.4,c=ink)
ax.scatter(-24.26,-102.4,color=ink,s=22,zorder=5)
for x,y,text in ((-34,-184,'终点'),(-208,-79,'1 弯'),(-242,98,'2 弯'),
                 (492,213,'3 弯'),(551,-101,'4 弯'),(-452,201,'草地 1,800 米'),
                 (-405,100,'砂地 1,400 米'),(492,-236,'草地 2,400 米')):
    ax.text(x,y,text,fontsize=8.7,color=ink,ha='center',va='center')
ax.text(104,7,'顺时针     /     第三弯分流，第四弯汇合',ha='center',va='center',fontsize=9.5,color=secondary)
ax.plot([-512,-412],[-199,-199],lw=1.25,c=ink,marker='|',ms=6)
ax.text(-462,-177,'100 m',color=ink,fontsize=8.5,ha='center')
label(.732,.798,'一周距离  /  米',13,ink,True)
label(.950,.75,'模型',10,secondary,False,'right')
label(.867,.75,'JRA',10,secondary,False,'right')
for j,name in enumerate(colours):
    yy=.692-.067*j
    r=report[name]
    label(.732,yy,labels[name],10.7,colours[name],True)
    label(.867,yy,f"{r['jra_m']:,.1f}",11,ink,False,'right')
    label(.950,yy,f"{r['reference_1m']:,.1f}",11,ink,False,'right')
    rule(.732,.950,yy-.033)
label(.732,.477,'模型参考线取内栏中轴向外 1 米。',9,secondary)
label(.732,.439,'蓝虚线为外圈，灰虚线为起跑支线。',9,secondary)
label(.732,.401,'交汇口局部走向按两端栏杆推算。',9,secondary)
rule(.045,.955,.324)
label(.045,.289,'第三弯纵断面',12.8,ink,True)
label(.955,.287,'纵轴为模型标高（米）     /     横轴为距终点的剩余距离（米）',9.5,secondary,False,'right')
profile=fig.add_axes([.073,.107,.875,.145],facecolor=paper)
for name,colour in colours.items():
    values = series(profiles,name,'s_axis_plus_1m y')
    remaining = report[name]['reference_1m']-values[:,0]
    profile.plot(remaining,values[:,1],lw=1.9,color=colour)
profile.set_xlim(1300.,0.)
profile.set_ylim(-.04,4.8)
profile.set_xticks(range(1200,-1,-200))
profile.set_yticks([0,1,2,3,4])
profile.tick_params(length=0,pad=6,labelsize=8.7,colors=secondary)
profile.grid(axis='both',color=light,lw=.56)
profile.spines[:].set_visible(False)
rule(.045,.955,.064)
label(.045,.035,'依据 JRA 京都赛道资料与本地模型测绘。标高与半径为该版本的模拟值，仅用于场景核验。',8.6,secondary)
label(.955,.035,'TRACK  /  01',9.3,ink,True,'right')
fig.savefig(track/'alignment.png',dpi=160,facecolor=paper)
