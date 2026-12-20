// Run node Authoring/rat_audio.cjs from the project. No external dependencies.
const fs = require('node:fs');
const path = require('node:path');
const app = path.resolve(__dirname, '../PortReference/Reference/app');
const out = path.resolve(__dirname, '../Assets/ChudSelect/Resources/RatAudio');
const samples = require(path.join(app, 'assets/sounds.json'));
const voices = require(path.join(app, 'src/ratvoice.json'));
fs.mkdirSync(out, {recursive:true});
let count = 0, changed = 0;
function save(name, bytes) {
    const dest = path.join(out, name);
    ++count;
    if (fs.existsSync(dest) && fs.readFileSync(dest).equals(bytes)) return;
    fs.writeFileSync(dest, bytes);
    ++changed;
}
const sampleRate = 24000;
function pcm(name, data) {
    if (!data.length || data.length%2) throw Error(name);
    const header = Buffer.alloc(44);
    header.write('RIFF');
    header.writeUInt32LE(data.length+36, 4);
    header.write('WAVEfmt ', 8);
    header.writeUInt32LE(16, 16);
    header.writeUInt16LE(1, 20);
    header.writeUInt16LE(1, 22);
    header.writeUInt32LE(sampleRate, 24);
    header.writeUInt32LE(sampleRate*2, 28);
    header.writeUInt16LE(2, 32);
    header.writeUInt16LE(16, 34);
    header.write('data', 36);
    header.writeUInt32LE(data.length, 40);
    save(name+'.wav', Buffer.concat([header,data]));
}
for (const id of 'swish swish_soft swish_hard snap clack wood imp_med imp_deep imp_heavy_firm k_hit k_step whoosh_med whoosh_slow rumble_short rumble rwhoosh riser stretch shutter boom_med pop_big_out glass cough scissors'.split(' ')) {
    const bytes = Buffer.from(samples[id], 'base64');
    if (bytes.toString('ascii',0,3)!=='ID3' && bytes[0]!==255) throw Error(id);
    save(id+'.mp3', bytes);
}
for (const id of 'lash raniel raniel2 hiding ash badflint badflint2 goodflint goodflint2 smogcough fix niccall'.split(' '))
    pcm('call_'+id, Buffer.from(voices[id][0], 'base64'));

// Render the exponential Web Audio chirps from fx.js once, including the attack and tail.
function render(id, ...notes) {
    const frames = Math.ceil(sampleRate*Math.max(...notes.map(n=>n[2]+n[3])));
    const wave = new Float32Array(frames);
    for (const [from,to,start,len,gain,tri] of notes) {
        let phase = 0;
        for (let j=0; j<len*sampleRate; j++) {
            const t=j/sampleRate, u=t/len;
            const level = gain*Math.min(1,t/.004)*Math.pow(.0001/gain, Math.max(0,u-.55)/.45);
            const s = Math.sin(phase);
            wave[Math.floor(start*sampleRate)+j] += level*(tri ? 2*Math.asin(s)/Math.PI : s);
            phase += 2*Math.PI*from*Math.pow(to/from,u)/sampleRate;
        }
    }
    const bytes = Buffer.alloc(frames*2);
    wave.forEach((v,i)=>bytes.writeInt16LE(Math.round(v*32767),2*i));
    pcm(id,bytes);
}
render('heartbeat',[103,47,0,.139,.16],[89,39,.132,.125,.098]);
render('cue',[653,1210,0,.074,.088]);
render('ignite',[739,988,0,.083,.086],[988,1479,.092,.13,.085],
    ...Array.from({length:9},(_,i)=>[2900+(i*541)%900,440,.044*i,.025,.026,true]));
render('misfire',[310,91,.06,.24,.096,true]);
render('rush',[154,32,0,.44,.36],[76,33,.13,.67,.25]);
render('confirm',[1240,754,0,.049,.077]);
render('lash',[213,43,.02,.17,.105,true]);
console.log(count+' Daniel clips verified, '+changed+' written.');
