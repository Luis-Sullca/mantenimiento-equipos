// Hoja de vida en formato Excel.
function descargarLibroVida() {
  const xml = s => String(s ?? "").replace(/[\u0000-\u0008\u000B\u000C\u000E-\u001F]/g,"")
    .replace(/&/g,"&amp;").replace(/</g,"&lt;").replace(/>/g,"&gt;").replace(/"/g,"&quot;").replace(/'/g,"&apos;");
  const financiero=rol==="adm", ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
  const columnas=["Fecha y hora","Tipo de evento","Detalle","Observaciones","Registrado por"].concat(financiero?["Costo (S/)"]:[]);
  const letras="ABCDEF", ultima=letras[columnas.length-1], equipo=EQ.find(e=>e.c===equipoHoja);
  function celda(v,col,fila,estilo) {
    const ref=letras[col]+fila;
    if(typeof v==="number" && Number.isFinite(v)) return '<c r="'+ref+'" s="'+estilo+'"><v>'+v+'</v></c>';
    return '<c r="'+ref+'" s="'+estilo+'" t="inlineStr"><is><t xml:space="preserve">'+xml(v)+'</t></is></c>';
  }
  function banda(texto,fila,estilo,alto) {
    let c=celda(texto,0,fila,estilo);
    for(let i=1;i<columnas.length;i++) c+=celda("",i,fila,estilo);
    return '<row r="'+fila+'" ht="'+alto+'" customHeight="1">'+c+'</row>';
  }
  const fechaHoy=new Date().toLocaleDateString("es-PE");
  const total=HIS.reduce((s,x)=>s+(typeof x.costo==="number"?x.costo:0),0);
  let filas=banda("COBERTURAS METÁLICAS  /  HUACHIPA",1,1,23)+
    banda("Hoja de vida del equipo",2,2,38)+
    banda(equipoHoja+"  ·  "+(equipo?equipo.n:""),3,3,27)+
    banda("Eventos: "+HIS.length+"   ·   Emitido: "+fechaHoy+(financiero?"   ·   Costo acumulado: S/ "+total.toFixed(2):""),4,4,24)+
    '<row r="5" ht="10" customHeight="1"/>'+
    '<row r="6" ht="27" customHeight="1">'+columnas.map((v,i)=>celda(v,i,6,5)).join("")+'</row>';
  HIS.forEach((x,i)=>{
    const fecha=new Date(x.fechaRegistro);
    const texto=Number.isNaN(fecha.getTime())?x.fechaRegistro:fecha.toLocaleString("es-PE",{year:"numeric",month:"2-digit",day:"2-digit",hour:"2-digit",minute:"2-digit"});
    const valores=[texto,x.tipoEvento,x.detalle,x.observaciones,x.usuarioRegistro||""].concat(financiero?[x.costo]:[]);
    const lineas=Math.max(1,Math.ceil(String(x.detalle||"").length/48),Math.ceil(String(x.observaciones||"").length/42));
    const n=i+7, alto=Math.min(150,Math.max(26,lineas*16+8));
    filas+='<row r="'+n+'" ht="'+alto+'" customHeight="1">'+valores.map((v,j)=>
      celda(v,j,n,financiero&&j===5&&typeof v==="number"?(i%2?9:8):(i%2?7:6))).join("")+'</row>';
  });
  const anchos=[25,20,46,44,24,18].slice(0,columnas.length).map((w,i)=>'<col min="'+(i+1)+'" max="'+(i+1)+'" width="'+w+'" customWidth="1"/>').join("");
  const hoja='<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'+
    '<worksheet xmlns="'+ns+'"><sheetViews><sheetView showGridLines="0" workbookViewId="0"><pane ySplit="6" topLeftCell="A7" activePane="bottomLeft" state="frozen"/></sheetView></sheetViews>'+
    '<sheetFormatPr defaultRowHeight="18"/><cols>'+anchos+'</cols><sheetData>'+filas+'</sheetData>'+
    '<autoFilter ref="A6:'+ultima+Math.max(6,HIS.length+6)+'"/><mergeCells count="4">'+
    [1,2,3,4].map(n=>'<mergeCell ref="A'+n+':'+ultima+n+'"/>').join("")+'</mergeCells>'+
    '<pageMargins left="0.3" right="0.3" top="0.5" bottom="0.5" header="0.2" footer="0.2"/></worksheet>';
  const font=(size,color,bold)=>'<font>'+(bold?"<b/>":"")+'<sz val="'+size+'"/><name val="Calibri"/><color rgb="'+color+'"/></font>';
  const fill=color=>'<fill><patternFill patternType="solid"><fgColor rgb="'+color+'"/><bgColor indexed="64"/></patternFill></fill>';
  const xf=(fontId,fillId,borderId,numFmtId,align,wrap)=>'<xf fontId="'+fontId+'" fillId="'+fillId+'" borderId="'+borderId+'" numFmtId="'+numFmtId+'" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyNumberFormat="1" applyAlignment="1"><alignment vertical="center" horizontal="'+align+'"'+(wrap?' wrapText="1"':'')+'/></xf>';
  const estilos='<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'+
    '<styleSheet xmlns="'+ns+'"><fonts count="4">'+font(11,"FF263747",false)+font(10,"FFFFFFFF",true)+font(23,"FFFFFFFF",true)+font(12,"FF136F70",true)+'</fonts>'+
    '<fills count="6"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill>'+
    fill("FF16334A")+fill("FF136F70")+fill("FFEAF4F2")+fill("FFF4F7F9")+'</fills>'+
    '<borders count="2"><border><left/><right/><top/><bottom/><diagonal/></border>'+
    '<border><left/><right/><top/><bottom style="thin"><color rgb="FFDCE5EA"/></bottom><diagonal/></border></borders>'+
    '<cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>'+
    '<cellXfs count="10">'+xf(0,0,0,0,"left",false)+xf(1,2,0,0,"left",false)+
    xf(2,2,0,0,"left",false)+xf(3,4,0,0,"left",false)+xf(0,5,0,0,"left",false)+
    xf(1,3,0,0,"left",false)+xf(0,0,1,0,"left",true)+xf(0,5,1,0,"left",true)+
    xf(0,0,1,4,"right",false)+xf(0,5,1,4,"right",false)+'</cellXfs>'+
    '<cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles></styleSheet>';

  const archivos = {
    "[Content_Types].xml":'<?xml version="1.0" encoding="UTF-8"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/></Types>',
    "_rels/.rels":'<?xml version="1.0" encoding="UTF-8"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>',
    "xl/workbook.xml":'<?xml version="1.0" encoding="UTF-8"?><workbook xmlns="'+ns+'" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Hoja de vida" sheetId="1" r:id="rId1"/></sheets></workbook>',
    "xl/_rels/workbook.xml.rels":'<?xml version="1.0" encoding="UTF-8"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>',
    "xl/styles.xml":estilos,
    "xl/worksheets/sheet1.xml":hoja
  };
  const blob = zipOpenXml(archivos);
  const url=URL.createObjectURL(blob), enlace=document.createElement("a");
  enlace.href=url; enlace.download="hoja-vida-"+equipoHoja.replace(/[^a-zA-Z0-9_-]/g,"_")+".xlsx";
  document.body.appendChild(enlace); enlace.click(); enlace.remove();
  setTimeout(()=>URL.revokeObjectURL(url),1000);
}
// ZIP sin compresion, con CRC-32 y directorio central.
function zipOpenXml(archivos) {
  const encoder=new TextEncoder(), partes=[], central=[];
  let posicion=0, tamCentral=0, cantidad=0;
  function bloque(n) {const a=new Uint8Array(n);return [a,new DataView(a.buffer)];}
  function crc32(bytes) {
    let crc=0xffffffff;
    for(const b of bytes) {crc^=b;for(let k=0;k<8;k++) crc=(crc>>>1)^((crc&1)?0xedb88320:0);}
    return (crc^0xffffffff)>>>0;
  }
  for(const [nombre,contenido] of Object.entries(archivos)) {
    const nombreBytes=encoder.encode(nombre), datos=encoder.encode(contenido), crc=crc32(datos);
    const [local,l]=bloque(30);
    l.setUint32(0,0x04034b50,true);l.setUint16(4,20,true);l.setUint16(6,0x800,true);
    l.setUint16(12,33,true);l.setUint32(14,crc,true);l.setUint32(18,datos.length,true);
    l.setUint32(22,datos.length,true);l.setUint16(26,nombreBytes.length,true);
    partes.push(local,nombreBytes,datos);
    const [dir,d]=bloque(46);
    d.setUint32(0,0x02014b50,true);d.setUint16(4,20,true);d.setUint16(6,20,true);d.setUint16(8,0x800,true);
    d.setUint16(14,33,true);d.setUint32(16,crc,true);d.setUint32(20,datos.length,true);
    d.setUint32(24,datos.length,true);d.setUint16(28,nombreBytes.length,true);d.setUint32(42,posicion,true);
    central.push(dir,nombreBytes); tamCentral+=46+nombreBytes.length;
    posicion+=30+nombreBytes.length+datos.length;cantidad++;
  }
  const [fin,f]=bloque(22);
  f.setUint32(0,0x06054b50,true);f.setUint16(8,cantidad,true);f.setUint16(10,cantidad,true);
  f.setUint32(12,tamCentral,true);f.setUint32(16,posicion,true);
  return new Blob([...partes,...central,fin],{type:"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"});
}


