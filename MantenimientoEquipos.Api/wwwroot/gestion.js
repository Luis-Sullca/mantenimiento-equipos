// Funciones de gestion y programacion conectadas a la API.
function escapar(valor) {
  return String(valor == null ? "" : valor).replace(/[&<>"']/g, function(c) {
    return {"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}[c];
  });
}
function enviarJson(url, metodo, datos) {
  return api(url, {method:metodo, headers:{"Content-Type":"application/json"}, body:JSON.stringify(datos)});
}
function gestion() {
  return '<h2>Gestión de equipos</h2><p class="sub">Registra equipos y actualiza sus nombres.</p>'+
    '<form class="panel" id="altaEquipo"><h3>Nuevo equipo</h3><label for="codigoNuevo">Código</label>'+
    '<input id="codigoNuevo" maxlength="20" required><label for="nombreNuevo">Nombre</label>'+
    '<input id="nombreNuevo" maxlength="120" required><label for="diasNuevo">Días hasta el primer preventivo</label>'+
    '<input id="diasNuevo" type="number" min="0" max="3650" value="30" required>'+
    '<button class="btn full">Registrar equipo</button></form>'+
    EQ.map(function(e,i) {
      return '<form class="panel editarEquipo" data-i="'+i+'"><strong>'+escapar(e.c)+'</strong>'+
        '<label for="nombreEq'+i+'">Nombre</label><input id="nombreEq'+i+'" maxlength="120" required value="'+escapar(e.n)+'">'+
        '<button class="btn sec" style="margin-top:10px">Guardar cambios</button></form>';
    }).join("");
}
function preventivos() {
  return '<h2>Programar preventivo</h2><p class="sub">La programación crea una orden de trabajo para la fecha elegida.</p>'+
    '<form class="panel" id="programar"><label for="eqPrev">Equipo</label><select id="eqPrev">'+
    EQ.map(function(e){return '<option value="'+escapar(e.c)+'">'+escapar(e.c+' · '+e.n)+'</option>'}).join("")+
    '</select><label for="fechaPrev">Fecha programada</label><input type="date" id="fechaPrev" required>'+
    '<button class="btn full">Programar mantenimiento</button></form>'+
    '<div class="panel"><h3>Preventivos registrados</h3>'+
    ORD.filter(function(o){return o.tipo==="Preventivo"}).map(function(o){
      return '<div class="fila"><div><strong>'+escapar(o.id+' · '+o.c)+'</strong><small>'+
      escapar(o.fecha ? o.fecha.slice(0,10) : "Sin fecha")+'</small></div><span>'+escapar(o.estado)+'</span></div>';
    }).join("")+'</div>';
}
RUTAS.push(["gestion","Gestión de equipos",["adm"]],["preventivos","Preventivos",["jefe"]]);
var pintarAnterior = pintar;
pintar = function() {
  var r = ruta();
  if(r==="gestion" || r==="preventivos") {
    nav();
    document.getElementById("vista").innerHTML = r==="gestion" ? gestion() : preventivos();
    enlazarGestion(r);
    return;
  }
  pintarAnterior();
  if(r==="reparaciones" && rol==="adm") {
    document.querySelectorAll("#vista > .panel").forEach(function(panel,i) {
      var o=ORD[i];
      if(!o || !o.op || o.estado!=="CierreOperativo") return;
      var form=document.createElement("form");
      form.className="paso";
      form.innerHTML='<strong>Cierre financiero</strong><label>Repuestos y servicios</label>'+
        '<input name="rep" maxlength="300" required><label>Costo total (S/)</label>'+
        '<input name="costo" type="number" min="0" max="99999999.99" step="0.01" required>'+
        '<button class="btn full">Registrar cierre financiero</button>';
      var labels=form.querySelectorAll("label");
      labels[0].htmlFor="repFin"+i; form.elements.rep.id="repFin"+i;
      labels[1].htmlFor="costoFin"+i; form.elements.costo.id="costoFin"+i;
      panel.appendChild(form);
      form.onsubmit=async function(ev) {
        ev.preventDefault();
        await guardarFormulario(form,async function(){
          var res=await enviarJson("/api/ordenes/"+encodeURIComponent(o.id)+"/cierre-financiero","POST",
            {repuestosServicios:form.elements.rep.value,costoTotal:Number(form.elements.costo.value)});
          toast(res.mensaje); await cargarDatos();
        });
      };
    });
  }
  if(r==="hoja") {
    var ex=document.getElementById("exp");
    if(ex) ex.onclick=descargarLibroVida;
  }
};
async function guardarFormulario(form, accion) {
  var b=form.querySelector("button"); b.disabled=true;
  try { await accion(); } catch(err) { toast(err.message); } finally { b.disabled=false; }
}
function enlazarGestion(r) {
  if(r==="gestion") {
    var alta=document.getElementById("altaEquipo");
    alta.onsubmit=async function(ev) {
      ev.preventDefault();
      await guardarFormulario(alta,async function(){
        var res=await enviarJson("/api/equipos","POST",{codigo:document.getElementById("codigoNuevo").value,
          nombre:document.getElementById("nombreNuevo").value,diasParaPreventivo:Number(document.getElementById("diasNuevo").value)});
        toast(res.mensaje); await cargarDatos();
      });
    };
    document.querySelectorAll(".editarEquipo").forEach(function(form) {
      form.onsubmit=async function(ev) {
        ev.preventDefault();
        var i=Number(form.dataset.i), e=EQ[i];
        await guardarFormulario(form,async function(){
          var res=await enviarJson("/api/equipos/"+encodeURIComponent(e.c),"PUT",{nombre:document.getElementById("nombreEq"+i).value});
          toast(res.mensaje); await cargarDatos();
        });
      };
    });
  } else {
    var form=document.getElementById("programar"), fecha=document.getElementById("fechaPrev");
    var hoy=new Date(); hoy.setMinutes(hoy.getMinutes()-hoy.getTimezoneOffset()); fecha.min=hoy.toISOString().slice(0,10);
    fecha.value=fecha.min;
    form.onsubmit=async function(ev) {
      ev.preventDefault();
      await guardarFormulario(form,async function(){
        var res=await enviarJson("/api/equipos/"+encodeURIComponent(document.getElementById("eqPrev").value)+"/preventivo","POST",{fecha:fecha.value});
        toast(res.mensaje+" "+res.codigoOrden); await cargarDatos();
      });
    };
  }
}
