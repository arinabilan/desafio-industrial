export interface Proveedor {
  idEntidad: number;
  rut: string;
  abreviacion: string | null;
  razonSocial: string;
}

export interface Marca {
  idMarca: number;
  marca: string;
}

export interface ProductoConsultaItem {
  idProducto: number;
  idEntidad: number | null;
  seccion: string | null;
  categoria: string | null;
  codigo: string | null;
  code: string | null;
  producto: string | null;
  nClientes: number | null;
  tipo: string | null;
  situacion: string | null;
  fui: string | null;
  marca: string | null;
  stockTotal: number;
  codigoN: string | null;
}

export interface ProductoConsultaResponse {
  total: number;
  items: ProductoConsultaItem[];
}

export interface ProductoPrincipal {
  idProducto: number;
  codigo: string | null;
  code: string | null;
  proveedor: string | null;
  producto: string | null;
}

export interface UnificacionItem {
  idProductoOrigen: number;
  idEntidadOrigen: number;
  idProductoDestino: number;
}

export interface UnificarRequest {
  unificaciones: UnificacionItem[];
}

export interface UnificarResultDto {
  idProductoOrigen: number;
  idProductoDestino: number;
  estado: string;
  detalle: string | null;
}

export interface UnificarResponse {
  mensaje: string;
  totalProcesados: number;
  totalExitosos: number;
  totalFallidos: number;
  resultados: UnificarResultDto[];
}
