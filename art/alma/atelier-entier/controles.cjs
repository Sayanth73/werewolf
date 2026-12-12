const fs = require('fs'), valid = require('gltf-validator'), assert=require('assert')
async function examiner(file) {
 const bytes=fs.readFileSync(file)
 const g=JSON.parse(bytes.subarray(20,20+bytes.readUInt32LE(12)))
 console.log(file, 'Skins',g.skins?.length, 'Bones',g.skins?.[0].joints.length,'Animations',g.animations?.map(a=>[a.name,a.channels.length,a.channels.filter(c=>c.target.path==='weights').length]))
 const members=[...new Set(g.meshes.flatMap(m=>m.extras?.targetNames||[]))]
 console.log('Morphs',members.join(', '),'Images',g.images?.length || 0)
 const r=await valid.validateBytes(new Uint8Array(bytes),{maxIssues:2000})
 const {numErrors,numWarnings,messages}=r.issues
 console.log(numErrors,'erreurs',numWarnings,'avertissements')
 for(const k of new Set(messages.map(m=>m.code))) {
  const list=messages.filter(m=>m.code===k)
  console.log(k,list.length,list[0].message.slice(0,110),list[0].pointer)
 }
 for(const mat of g.materials.filter(m=>m.name==='Bois')){
   const [r,g,b]=mat.pbrMetallicRoughness.baseColorFactor
   assert(r>g && g>b && b>0)
 }
 assert(!numErrors && !numWarnings && members.includes('MouthOpen') && members.includes('Blink.L') && members.includes('Blink.R'))
 assert(g.animations?.some(a=>a.channels.some(c=>c.target.path==='weights') && a.channels.some(c=>c.target.path==='rotation')))
 assert(g.skins[0].joints.length>=52 && !g.images)
}
;(async()=>{for(const f of process.argv.slice(2))await examiner(f)})()
