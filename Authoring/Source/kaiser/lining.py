# Flexible arming suit and mantle hinges under the separate hard shells.
def seam(a,c,origin,at,w,h,length):
 x,y,z=origin
 profile=[];ks=[]
 for i in range(13):
  f=i/12;r=.88+.095*cos(pi*f*2)+.017*cos(12*pi*f)
  profile.append((z+(f-.5)*length,w*r,h*r))
  ks.append({a:f,c:1-f})
 loft(ks,x,y,profile,at,24)
for side in [-1,1]:
 tag=str(side)
 seam('Arm'+tag,'Elbow'+tag,(side*.639,0,2.155),black,.137,.138,.377)
 seam('Hip'+tag,'Knee'+tag,(side*.275,-.07,.969),blue,.149,.153,.386)
 seam('Clavicle'+tag,'Arm'+tag,(side*.571,0,2.698),black,.177,.191,.385)
 seam('Body','Hip'+tag,(side*.254,0,1.72),black,.179,.158,.339)
seam('Neck','Chest',(0,-.023,2.92),blue,.153,.133,.299)
seam('Chest','Spine',(0,0,2.367),black,.345,.224,.398)
seam('Spine','Body',(0,0,2.082),black,.303,.195,.316)
# Dense basal ridges under the jaw catch a thin silver rim on the sides.
for side in [-1,1]:
 plate('Neck',[(side*.026,-.148,2.894),(side*.135,-.112,3.078),(side*.185,-.061,3.055),(side*.184,-.113,2.884)],blue,steel)
 plate('Chest',[(0,-.364,2.734),(side*.257,-.303,2.861),(side*.334,-.194,3.061),(side*.172,-.232,2.958)],blue,iron,.031)
 for i in range(3):
  bar('Chest',(side*(.179+i*.049),-.341+i*.018,2.798+i*.021),(side*(.243+i*.046),-.302+i*.028,2.847+i*.044),.011,edge,.007)

