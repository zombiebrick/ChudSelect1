import {uiIcon} from './icons.js'
export const ids=['burger','pickle','rat','crab','kaiser']
export const tint=['#ff7230','#a1d93c','#b26bfe','#41e5d3','#ffa3a3']
export const names=['Ben Burgerbuns','Broccosloan','Daniel the Rat','Kacper','Crickykaiser']
export const roles=['Rapid-fire skirmisher','Briar knight / colossus','Melee assassin','Ranged mage','Iron juggernaut']
export const keys=['Q','E','C','R']
const ids2=[['burgerball','chud','moderator','spaceglider'],['buckshot','jar','hop','broc'],['whip','bait','dive','swarm'],['bober','napfield','drift','bigsleep'],['mace','shards','siphon','curse']]
export const skillURL=(h,i)=>uiIcon(h==='broc'?['mower','quake','five','finish'][i]:h==='human'?['chill','rush','heal','rebind'][i]:ids2[ids.indexOf(h)][i],keys[i])
export const $=id=>document.getElementById(id)
export const fmt=time=>Math.floor(time/60)+':'+String(Math.floor(time%60)).padStart(2,'0')
export const clamp=(x,a,b)=>Math.min(Math.max(a,x),b)
export const modes=['coop','duel','siege','ffa','sandbox']
export const titles=['Crab Hunt','First Blood','ARAM Mayhem','Free for all','Sandbox']
export const goals=['Stormbreak Cove','First elimination wins','Shop · Draft · Break the core','Last one standing','Test every ability']
export const thumbs={}
const paths={
coop:'<path d="M4 4l6 7 4-9 3 11-6 6 4 3 5-5 5 5 4-3-6-6 3-11 4 9 6-7 3 11-7 9 6 4-2 4-7-4-1 2 6 6-4 2-6-5h-8l-6 5-4-2 6-6-1-2-7 4-2-4 6-4-7-9zM13 24l5 3-1-5zm14 0-5 3 1-5z" fill-rule="evenodd"/>',

ffa:'<path d="M20 1l5 11 12-3-6 11 6 11-12-3-5 11-5-11-12 3 6-11L3 9l12 3zM20 13l-6 7 6 7 6-7z" fill-rule="evenodd"/>',
duel:'<path d="M2 2l7 1 18 18-6 6L3 9zm36 0-1 7-10 10-6-6 10-10zM15 19l6 6L9 37l-6-6zM24 20l13 12-5 5-14-12z"/><path d="M16 31l15-15M9 16l15 15" stroke="currentColor" stroke-width="4" stroke-linecap="round"/>',
siege:'<path d="M4 3h7v6h5V3h8v6h5V3h7v13l-5 4 2 11 3 2v4H23V26a3 3 0 0 0-6 0v11H4v-4l3-2 2-11-5-4z"/>',
sandbox:'<path fill-rule="evenodd" d="M20 1a19 19 0 1 0 19 19H23v-3H39A19 19 0 0 0 20 1m0 5a14 14 0 1 0 .01 0zM20 10a10 10 0 1 0 .01 0m0 5a5 5 0 1 0 .01 0Z"/><path d="M19 19L32 6" stroke="currentColor" stroke-width="3"/><path d="M26 14l1-7 7-7v6h6l-7 7z"/>',
bot:'<path fill-rule="evenodd" d="M18 5a3 3 0 1 1 4 0v5h7q6 0 6 6v11q0 6-6 6H11q-6 0-6-6V16q0-6 6-6h7zM13 16a3 4 0 1 0 .1 0M27 16a3 4 0 1 0 .1 0M14 26v3h12v-3zM0 17h3v9H0zM37 17h3v9h-3z"/>',
audio:'<path d="M3 14h7l11-9v30l-11-9H3z"/><path d="M26 13q7 7 0 14M31 7q13 13 0 26" stroke="currentColor" fill="none" stroke-width="3.8" stroke-linecap="round"/>',
mute:'<path d="M3 14h7l11-9v30l-11-9H3z"/><path d="M26 15l10 10m0-10L26 25" stroke="currentColor" stroke-width="3.5" stroke-linecap="round"/>',
pad:'<path fill-rule="evenodd" d="M13 7L9 7Q4 8 2 19T2 33Q6 37 14 28H26Q34 37 38 33T38 19Q36 8 31 7H27Q20 10 13 7M10 13v4H6v3h4v4h3v-4h4v-3h-4v-4zM26 18a2.4 2.4 0 1 0 .01 0M32 13a2.4 2.4 0 1 0 .01 0"/>',
gear:'<path fill-rule="evenodd" d="M16 1h8l1 5 4 2 5-1 4 7-4 4v4l4 4-4 7-5-1-4 2-1 5h-8l-1-5-4-2-5 1-4-7 4-4v-4l-4-4 4-7 5 1 4-2zM20 12a8 8 0 1 0 .01 0"/>',
next:'<path d="M3 6h9l12 14-12 14H3l12-14zm15 0h9l12 14-12 14h-9l12-14z"/>',
friend:'<circle cx="14" cy="12" r="8"/><path d="M1 35v-4q0-10 13-10t13 10v4zm28-3v-3q0-6-6-9 13 0 14 12zm-6-14q4-5 1-12 9 0 8 7-1 6-9 5z"/>',
check:'<path d="M2 22l6-6 8 8L33 6l6 6-23 23z"/>',
chev:'<path d="M4 22L20 7l16 15-5 5-11-10L9 27z"/>',
close:'<path d="M7 7l26 26m0-26L7 33" stroke="currentColor" stroke-width="6" stroke-linecap="round"/>',
star:'<path d="M20 0l6 13 14 2-10 10 2 14-12-7-12 7 2-14L0 15l14-2z"/>',
rotate:'<path d="M20 15C-6 15-3 30 15 30M25 30c20 0 17-15-2-15" stroke="currentColor" stroke-width="3.5" fill="none"/><path d="M11 23l10 7-10 7zM25 8l-9 7 9 6z"/>',
alert:'<path fill-rule="evenodd" d="M20 2L40 37H0zM18 14l1 12h3l1-12zm2.5 14a2.4 2.4 0 1 0 .01 0"/>',
}
export const icon=n=>`<svg class="icon" viewBox="0 0 40 40" aria-hidden="true" fill="currentColor">${paths[n]}</svg>`
export function logo(id){
const lettering=(word,y,color)=>[22,17,13,9,0].map((stroke,i)=>`<text x="228" y="${y+[8,8,5,0,0][i]}" text-anchor="middle" textLength="356" lengthAdjust="spacingAndGlyphs" stroke-width="${stroke}" stroke="${['#100f23','#bd4324','#4b1c2a','#201526','none'][i]}" fill="url(#${color+id})">${word}</text>`).join('')
return `<svg viewBox="0 0 460 212" role="img" aria-label="Chud Select"><defs>
<linearGradient id="cream${id}" x1="0" x2="0" y1="0" y2="1"><stop stop-color="white" offset=".44"/><stop offset=".48" stop-color="#ffedbc"/><stop offset=".86" stop-color="#ffc65c"/></linearGradient>
<linearGradient id="gold${id}" x1="0" x2="0" y1="0" y2="1"><stop stop-color="#fff59c" offset=".22"/><stop offset=".56" stop-color="#ffca25"/><stop offset=".58" stop-color="#ffa216"/><stop offset="1" stop-color="#fa571b"/></linearGradient></defs>
<g stroke-linejoin="round" transform="translate(2 1) rotate(-4 225 120)">
<g fill="#ff7925" stroke="#281627" stroke-width="8"><path d="M92 150C17 140 60 108 15 58c32 1 33 31 67 25-23-25-18-36-13-55 14 32 54 7 93 38 10-34 36-19 53-45 0 23 4 23 16 24 30-7 16-21 48-37-11 43 82 16 51 68q55-3 68-43 11 24 3 56 26-4 41-20c1 55-59 75-98 86Z"/></g>
<path fill="#ffdc28" d="M64 115L44 87l55 12-8-34 113 15 61-48-4 30 131 19-21 27 44-9-28 27z"/>
<g style="font:italic 900 107px Punch;letter-spacing:-3px">${lettering('CHUD',99,'cream')}${lettering('SELECT',173,'gold')}</g>
<g fill="#fff6bb"><path d="M113 17l4 12 12 4-12 4-4 12-4-12-12-4 12-4zM376 135l4 15 14 4-14 4-4 15-4-15-14-4 14-4zM39 137l3 8 8 3-8 3-3 8-3-8-8-3 8-3z"/></g></g></svg>`
}
