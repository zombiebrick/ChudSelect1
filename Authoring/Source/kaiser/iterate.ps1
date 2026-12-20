$a=$PSScriptRoot
$text=Get-Content "$a/pass1.py" -Raw
function Replace-Section($start,$end,$file) {
 $i=$script:text.IndexOf($start)
 $j=$script:text.IndexOf($end,$i)
 $script:text=$script:text.Substring(0,$i)+(Get-Content "$a/$file.py" -Raw)+[Environment]::NewLine+$script:text.Substring($j)
}
Replace-Section '# Anatomical' 'for side in (-1,1):' 'soul'
Replace-Section ' # Overlapping wing' ' bead(el,x' 'wing'
Replace-Section '# Cathedral bell' '# Full enclosed' 'maul'
Replace-Section '# Full enclosed' "bone('Eclipse'" 'mask'
$text=$text.Replace('# A heavy reliquary',(Get-Content "$a/limbDetail.py" -Raw)+[Environment]::NewLine+'# A heavy reliquary')
$text=$text.Replace('# A split plated',(Get-Content "$a/engrave.py" -Raw)+[Environment]::NewLine+'# A split plated')
$text=$text.Replace("seal('Body',0,-.358,1.922,.103)","diamond('Body',0,-.36,1.93,.098,.119,gold,iron)")
$text=$text.Replace("# A heavy reliquary",(Get-Content "$a/lining.py" -Raw)+[Environment]::NewLine+"# A heavy reliquary").Replace("V((0,-.045,3.08))","V((0,-.069,3.012))")
Replace-Section "if mog:" "mesh=b.data.meshes.new" "ascended"
$text=$text.Replace("if mog:",(Get-Content "$a/dorsal.py" -Raw)+[Environment]::NewLine+"if mog:").Replace("3.012))","2.997))").Replace("save('06-","save('06-")
$text=$text.Replace("attr.data.foreach_set", "arr[:,3]=1-np.array([1 if c==soul or c==fire else 0 for c in colors]).repeat(counts)
attr.data.foreach_set").Replace("mesh.materials.append(mat)","glow=nodes.new('ShaderNodeMath');glow.operation='SUBTRACT';glow.inputs[0].default_value=1
tree.links.new(col.outputs[1],glow.inputs[1]);tree.links.new(glow.outputs[0],p.inputs['Emission Strength']);tree.links.new(col.outputs[0],p.inputs['Emission Color'])
mesh.materials.append(mat)")
$text | Set-Content "$a/cathedral.py"



