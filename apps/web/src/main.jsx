import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter, Route, Routes } from 'react-router'
import { IrAlInicio, Marco, RequiereSesion, VistaPorRol } from './componentes'
import { rolesDe } from './casosDeUso'
import { ANALISTA, INVERSIONISTA, PRODUCTOR } from './roles'
import { ProveedorSesion } from './sesion'
import Login from './pages/account/Login'
import Registro from './pages/account/Registro'
import VerificarCuenta from './pages/account/VerificarCuenta'
import Identidad from './pages/account/Identidad'
import { RevisionIdentidad, RevisionPredio } from './pages/account/RevisionesAnalista'
import AdminUsuarios from './pages/admin/AdminUsuarios'
import Bitacora from './pages/admin/Bitacora'
import NuevoProyecto from './pages/projects/NuevoProyecto'
import MisProyectos from './pages/projects/MisProyectos'
import Documentos from './pages/projects/Documentos'
import Evaluacion from './pages/projects/Evaluacion'
import EvaluarProyecto from './pages/projects/EvaluarProyecto'
// Sprint 2: catálogo, simulador e inversión, conectados a la API
import Catalogo from './pages/investments/Catalogo'
import Simulador from './pages/investments/Simulador'
import Inversiones from './pages/investments/Inversiones'
import Invertir from './pages/investments/Invertir'
import Contrato from './pages/investments/Contrato'
import PagoQr from './pages/investments/PagoQr'
import Portafolio from './pages/investments/Portafolio'
import Constancia from './pages/investments/Constancia'
// Sprint 3: ronda, operación, expediente y liquidación
import Rondas from './pages/operations/Rondas'
import Ronda from './pages/operations/Ronda'
import Compra from './pages/operations/Compra'
import Traslado from './pages/operations/Traslado'
import Avance from './pages/operations/Avance'
import AvancesPendientes from './pages/operations/AvancesPendientes'
import AvancesRecibidos from './pages/operations/AvancesRecibidos'
import Incidencias from './pages/operations/Incidencias'
import NuevaIncidencia from './pages/operations/NuevaIncidencia'
import Incidencia from './pages/operations/Incidencia'
import Reclamos from './pages/operations/Reclamos'
import CierreProyecto from './pages/closing/CierreProyecto'
import MiLiquidacion from './pages/closing/MiLiquidacion'
import Liquidacion from './pages/closing/Liquidacion'
import Expedientes from './pages/closing/Expedientes'
import Expediente from './pages/closing/Expediente'
import '@fontsource/bitter/500.css'
import '@fontsource/bitter/700.css'
import '@fontsource/source-sans-3/400.css'
import '@fontsource/source-sans-3/600.css'
import '@fontsource/source-sans-3/700.css'
import '@fontsource/zilla-slab/400.css'
import '@fontsource/zilla-slab/600.css'
import '@fontsource/zilla-slab/700.css'
import './estilos.css'
import { iniciarSincronizacion } from './colaAvances'
import { aplicarEstilo, estiloGuardado } from './estilo'

// El estilo elegido se aplica antes de pintar, para que no parpadee.
aplicarEstilo(estiloGuardado())

// PWA (RNF-04, RNF-08): instalable y abre sin señal. En desarrollo no se registra, para no guardar archivos viejos.
if (import.meta.env.PROD && 'serviceWorker' in navigator) navigator.serviceWorker.register('/sw.js')
iniciarSincronizacion()

/** Rutas de un caso de uso: solo entran sus actores y el Administrador (casosDeUso.js). */
const CU = (id, rutas) => (
  <Route key={id} element={<RequiereSesion roles={rolesDe(id)} />}>
    {rutas}
  </Route>
)

createRoot(document.getElementById('root')).render(
  <StrictMode>
    <ProveedorSesion>
      <BrowserRouter>
        <Routes>
          <Route element={<Marco />}>
            {/* Zona pública: registrarse e iniciar sesión */}
            <Route path="/ingresar" element={<Login />} />
            <Route path="/registro" element={<Registro />} />
            <Route path="/verificar-cuenta" element={<VerificarCuenta />} />

            {/* Una pestaña por caso de uso (diagrama D1). */}
            {CU('identidad', [
              <Route
                key="i"
                path="/identidad"
                element={
                  <VistaPorRol
                    vistas={[
                      {
                        roles: [INVERSIONISTA, PRODUCTOR],
                        etiqueta: 'Solicitante',
                        elemento: <Identidad />,
                        admin: false,
                      },
                      {
                        roles: [ANALISTA],
                        etiqueta: 'Analista',
                        elemento: <RevisionIdentidad />,
                      },
                    ]}
                  />
                }
              />,
            ])}
            {CU('usuarios', [<Route key="u" path="/admin/usuarios" element={<AdminUsuarios />} />])}
            {CU('bitacora', [<Route key="b" path="/admin/bitacora" element={<Bitacora />} />])}
            {CU('postular', [
              <Route key="p" path="/proyectos" element={<MisProyectos />} />,
              <Route key="pn" path="/proyectos/nuevo" element={<NuevoProyecto />} />,
              <Route key="pe" path="/proyectos/:id/editar" element={<NuevoProyecto />} />,
              <Route key="pd" path="/proyectos/documentos" element={<Documentos />} />,
            ])}
            {CU('evaluar', [
              <Route
                key="e"
                path="/evaluacion"
                element={
                  <div className="pila">
                    <Evaluacion />
                    <RevisionPredio />
                  </div>
                }
              />,
              <Route key="ei" path="/evaluacion/:id" element={<EvaluarProyecto />} />,
            ])}
            {CU('catalogo', [<Route key="c" path="/catalogo" element={<Catalogo />} />, <Route key="ci" path="/catalogo/:id" element={<Simulador />} />])}
            {CU('invertir', [
              <Route key="v" path="/inversiones" element={<Inversiones />} />,
              <Route key="vn" path="/inversiones/nueva/:proyectoId" element={<Invertir />} />,
              <Route key="vc" path="/inversiones/:id/contrato" element={<Contrato />} />,
              <Route key="vp" path="/inversiones/:id/pago" element={<PagoQr />} />,
            ])}
            {CU('ronda', [<Route key="r" path="/rondas" element={<Rondas />} />, <Route key="ri" path="/rondas/:id" element={<Ronda />} />])}
            {CU('compra', [<Route key="co" path="/compra" element={<Compra />} />])}
            {CU('traslado', [<Route key="t" path="/traslado" element={<Traslado />} />])}
            {CU('avance', [
              <Route
                key="a"
                path="/avance"
                element={
                  <VistaPorRol
                    vistas={[
                      {
                        roles: [PRODUCTOR],
                        etiqueta: 'Productor',
                        elemento: <Avance />,
                      },
                      {
                        roles: [ANALISTA],
                        etiqueta: 'Analista',
                        elemento: <AvancesRecibidos />,
                      },
                    ]}
                  />
                }
              />,
              <Route key="ap" path="/avance/pendientes" element={<AvancesPendientes />} />,
            ])}
            {CU('incidencias', [
              <Route key="n" path="/incidencias" element={<Incidencias />} />,
              <Route key="nn" path="/incidencias/nueva" element={<NuevaIncidencia />} />,
              <Route key="ni" path="/incidencias/:id" element={<Incidencia />} />,
            ])}
            {CU('reclamos', [<Route key="s" path="/reclamos" element={<Reclamos />} />])}
            {CU('liquidar', [
              <Route
                key="l"
                path="/liquidacion"
                element={
                  <VistaPorRol
                    vistas={[
                      {
                        roles: [PRODUCTOR],
                        etiqueta: 'Productor',
                        elemento: <CierreProyecto />,
                      },
                      {
                        roles: [ANALISTA],
                        etiqueta: 'Analista',
                        elemento: <Liquidacion />,
                      },
                      {
                        roles: [INVERSIONISTA],
                        etiqueta: 'Inversionista',
                        elemento: <MiLiquidacion />,
                      },
                    ]}
                  />
                }
              />,
            ])}
            {CU('expediente', [
              <Route key="x" path="/expedientes" element={<Expedientes />} />,
              <Route key="xi" path="/expedientes/:id" element={<Expediente />} />,
            ])}
            {CU('portafolio', [
              <Route key="f" path="/portafolio" element={<Portafolio />} />,
              <Route key="fc" path="/portafolio/:id" element={<Constancia />} />,
            ])}

            <Route path="/inicio" element={<IrAlInicio />} />
            <Route path="*" element={<IrAlInicio />} />
          </Route>
        </Routes>
      </BrowserRouter>
    </ProveedorSesion>
  </StrictMode>,
)
