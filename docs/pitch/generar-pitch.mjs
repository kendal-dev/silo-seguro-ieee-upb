import fs from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
const base=path.dirname(fileURLToPath(import.meta.url));
const library=process.env.ARTIFACT_TOOL_ENTRY;
const {Presentation,PresentationFile}=await import(library?pathToFileURL(library).href:'@oai/artifact-tool');
const deck=Presentation.create({slideSize:{width:1280,height:720}});
const bg='#0B2030',white='#F7F5EE',muted='#BED1D5',cyan='#79DBE6',gold='#F0C674',red='#FF9287',green='#88DBAD',panel='#173748';
const image=await fs.readFile(path.join(base,'modelo-silo.png'));
const sections=[];
let s,items,entry;
function slide(title,seconds,speech,source){
 s=deck.slides.add(); s.background.fill=bg; items=[];
 entry={title,seconds,speech,source,items};sections.push(entry);
 s.speakerNotes.textFrame.setText(speech+'\n\nFuente: '+source);
}
function shape(kind,x,y,w,h,fill){
 return s.shapes.add({geometry:kind,position:{left:x,top:y,width:w,height:h},fill,
 line:{style:'solid',fill:'none',width:0}});
}
function rect(x,y,w,h,color){shape('rect',x,y,w,h,color);items.push({type:'rect',x,y,w,h,color});}
function txt(str,x,y,w,size,color=white,bold=false){
 const t=shape('textbox',x,y,w,size*1.45,'none');t.text=str;
 t.text.style={typeface:bold?'Aptos Display':'Aptos',fontSize:size,color,bold,wrap:'none',verticalAlignment:'top',insets:{top:0,bottom:0,left:0,right:0}};
 items.push({type:'text',str,x,y,w,size,color,bold});
}
function heading(){txt(entry.title,70,65,1160,54,white,true);}
function photo(x,y,w,h){
 s.images.add({blob:image.buffer.slice(image.byteOffset,image.byteOffset+image.byteLength),contentType:'image/png',fit:'contain',alt:'Modelo digital de la maqueta de Silo Seguro',position:{left:x,top:y,width:w,height:h}});
 items.push({type:'image',x,y,w,h});
}
function card(x,y,w,h,accent,label,detail){
 rect(x,y,w,h,panel);rect(x,y,7,h,accent);txt(label,x+26,y+28,w-40,32,accent,true);
 txt(detail,x+26,y+91,w-40,28);
}
slide('¿Prenderías el ventilador ahora?',15,'Prender el ventilador es fácil. Lo difícil es saber cuándo. Imaginen que acaban de revisar la soya y afuera cambia el tiempo. ¿Qué harían antes de prenderlo? Somos SekaiXR Labs.','Guion del proyecto, apertura y decisión. Imagen del modelo del equipo.');
txt('Silo Seguro',72,115,670,36,cyan,true);txt('¿Prenderías el',66,205,740,83,white,true);txt('ventilador ahora?',66,307,760,83,white,true);
photo(825,128,380,380);txt('Modelo de la maqueta',848,532,390,26,muted);
txt('SekaiXR Labs',72,623,600,29);
slide('El grano cambia entre rondas',22,'Santa Cruz tiene el ochenta y cinco por ciento de la capacidad de silos de Bolivia. El operario hace su ronda y anota cómo está el grano. Entre una visita y la siguiente, el aire puede cambiar. Ventilar en el momento equivocado puede meter más agua al silo.', 'Respuestas a los mentores, §2. MDPyEP/DGAPIEP, Programa de almacenamiento de alimentos. Mentor de soya, primera tanda.');
heading();txt('85 %',60,204,600,155,cyan,true);txt('de la capacidad de silos de Bolivia',75,444,880,49,white,true);txt('está en Santa Cruz.',75,514,820,49);txt('Fuente: MDPyEP / DGAPIEP',76,633,750,24,muted);
slide('¿Cuándo ayuda el aire de afuera?',32,'La primera pregunta es si el grano necesita ventilación. Después, la placa compara cuánta agua lleva el aire exterior con el aire entre los granos. También revisa si al entrar podría condensarse. Si el grano necesita aire y ese aire puede secarlo, pide ventilación. Si el aire puede mojarlo, espera. El tablero muestra el motivo.', 'Esquema de proceso, §§2 y 3. Lógica del firmware.');
heading();txt('Si el grano necesita ventilación…',70,180,1120,40,muted);
card(70,286,552,240,green,'Aire que puede secar','Pedir ventilación');
card(650,286,560,240,gold,'Riesgo de humedecer','Esperar');
slide('La placa decide en el silo',21,'AGI, OPI y AgroLog ya ofrecen control por aire exterior. En nuestra maqueta, el ESP32 toma la decisión localmente y el tablero permite leer el motivo. En la prueba documentada, la laptop enviaba el clima de Santa Cruz. Si falta un dato exterior válido, la regla automática espera.', 'Respuestas a los mentores, §1. Bitácora, 12:05. Esquema, §2.');
heading();txt('AGI, OPI y AgroLog ya ofrecen aireación controlada.',72,178,1150,38,muted);
card(70,315,550,205,cyan,'ESP32','Decisión local');
card(649,315,560,205,cyan,'Tablero','Motivo de la decisión');
slide('La puerta abierta bloqueó la orden',24,'Este registro salió de la placa durante el armado. La puerta figura abierta y la orden al ventilador está en cero. Así comprobamos qué pidió el controlador. La prueba de parada física requiere ver el motor girar y detenerse. La cámara puede pedir freno. La decisión de arrancar queda en la regla local.', 'ia/datos/serie-2026-12-05.csv, primera fila de datos (10:43:41): puerta=1, estado=puerta, duty=0. Bitácora, 10:43 y 12:45. Esquema, §1.');
heading();txt('Registro de la placa',70,190,1000,32,muted);
card(70,270,550,220,red,'Puerta','Abierta');
card(649,270,560,220,red,'Orden al ventilador','Apagado');
txt('Parada física del motor pendiente de verificar.',70,565,1140,37,white);
slide('¿Qué cambió desde mi ronda?',20,'El operario recorre los silos y toma sus lecturas. El gemelo permite ubicar cada lectura por altura sin entrar. Para el piloto queremos contrastar las rondas y señalar dónde cambió la temperatura. El equipo ya escribió el registro de ronda. Falta probarlo en el visor.', 'Esquema, §§3, 5 y 6. Nota del mentor, actualización de las 20:30. Modelo digital del proyecto.');
heading();photo(60,174,410,410);txt('Modelo digital',122,608,380,26,muted);
txt('En el visor',530,216,610,34,cyan,true);txt('Ubicar lecturas por altura.',530,275,700,42);
txt('Próxima prueba',530,407,620,34,gold,true);txt('Comparar dos rondas.',530,466,700,42);
slide('¿Cuándo conviene evitar la secadora?',22,'La soya llega al acopio, pasa por limpieza y, si hace falta, por secado antes de almacenarse. El mentor nos planteó otro camino para lotes casi secos. Queremos probar si alcanza la aireación del silo y medir cómo cambia la humedad antes de decidir cuándo conviene usar esa ruta.', 'Esquema, §§7 y 8. Desvío propuesto para el piloto.');
heading();const stages=['Recepción','Prelimpieza','Secadora','Silo','Despacho'];
for(let i=0;i<stages.length;i++){const x=68+i*236;rect(x,248,207,102,i===3?'#245467':panel);txt(stages[i],x+12,276,193,29,i===3?cyan:white,true);if(i<4)txt('›',x+208,266,31,38,muted);}
rect(403,351,4,106,gold);rect(403,453,473,4,gold);rect(872,350,4,106,gold);
txt('Piloto: lote casi seco directo al silo',312,503,820,37,gold,true);
slide('Buscamos un acopio para el piloto',24,'Somos SekaiXR Labs. Conectamos la placa, el tablero y el gemelo del silo. Queremos trabajar con un operario y un jefe de planta para contrastar cada decisión, comparar horas de ventilación frente al temporizador y seguir la humedad del lote. ¿Quién nos puede presentar a un acopio de Santa Cruz?', 'Guion, cierre. Esquema, §8. Equipo en la portada original. Duración del piloto por acordar.');
heading();txt('¿Quién nos presenta a un',70,195,1150,70,white,true);txt('jefe de planta en Santa Cruz?',70,284,1160,70,cyan,true);
txt('Compararemos decisiones, horas de ventilación y humedad.',73,454,1140,35);
txt('SekaiXR Labs',74,586,400,29,white,true);txt('Daniel · Denzel · Luis Miguel · Orlando',74,633,1000,26,muted);
const total=sections.reduce((sum,p)=>sum+p.seconds,0);
if(total!==180)throw new Error('Revisar tiempos: '+total);
const esc=v=>String(v).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
function svg(item){
 const {type,x,y,w,h,color,str,size,bold}=item;
 if(type==='rect')return '<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" fill="'+color+'"/>';
 if(type==='image')return '<image x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" href="data:image/png;base64,'+image.toString('base64')+'"/>';
 return '<text x="'+x+'" y="'+(y+size*.99)+'" fill="'+color+'" font-family="Aptos,Segoe UI,Arial,sans-serif" font-size="'+size+'" font-weight="'+(bold?700:400)+'">'+esc(str)+'</text>';
}
const body=sections.map(p=>'<section aria-label="'+esc(p.title)+'"><svg viewBox="0 0 1280 720" role="img"><title>'+esc(p.title)+'</title><rect width="1280" height="720" fill="'+bg+'"/>'+p.items.map(svg).join('')+'</svg></section>').join('\n');
const html='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Silo Seguro · SekaiXR Labs</title><style>*{box-sizing:border-box}body{margin:0;background:#07151f}section{display:none;height:100vh;align-items:center;justify-content:center}section.on{display:flex}svg{width:100%;height:100%}@page{size:1280px 720px;margin:0}@media print{section,section.on{display:block;height:720px;width:1280px;break-after:page}}</style>'+body+'<script>const pages=[...document.querySelectorAll("section")];function show(n){n=Math.max(1,Math.min(pages.length,Number(n)||1));pages.forEach((p,i)=>p.classList.toggle("on",i===n-1));return n}let n=show(location.hash.slice(1));function go(i){location.hash=show(i)}onhashchange=()=>n=show(location.hash.slice(1));onkeydown=e=>{if(["ArrowRight"," ","PageDown"].includes(e.key))go(n+1);if(["ArrowLeft","PageUp"].includes(e.key))go(n-1);if(e.key==="Home")go(1);if(e.key==="End")go(pages.length)};onclick=e=>go(n+(e.clientX<innerWidth*.25?-1:1));</script></html>';
await fs.writeFile(path.join(base,'index.html'),html);
let elapsed=0;const time=v=>Math.floor(v/60)+':'+String(v%60).padStart(2,'0');
await fs.writeFile(path.join(base,'GUION-3MIN.md'),'# Silo Seguro · Guion de Daniel\n\n'+sections.map((p,i)=>{const start=elapsed;elapsed+=p.seconds;return '## '+(i+1)+'. '+p.title+' · '+time(start)+'–'+time(elapsed)+'\n\n'+p.speech+'\n\nFuente: '+p.source;}).join('\n\n')+'\n');
const temp=process.env.PITCH_PREVIEWS || path.join(base,'_capturas');
await fs.mkdir(temp,{recursive:true});
for(const [i,p] of deck.slides.items.entries()){
 const png=await deck.export({slide:p,format:'png',scale:1});
 await fs.writeFile(path.join(temp,'lamina-'+String(i+1).padStart(2,'0')+'.png'),new Uint8Array(await png.arrayBuffer()));
}
await (await PresentationFile.exportPptx(deck)).save(path.join(base,'silo-seguro-pitch.pptx'));

