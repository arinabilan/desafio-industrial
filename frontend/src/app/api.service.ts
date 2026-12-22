import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../environments/environment';
import {
  Marca,
  ProductoConsultaResponse,
  ProductoPrincipal,
  Proveedor,
  UnificarRequest,
  UnificarResponse
} from './models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getProveedores(q?: string, marca?: string): Observable<Proveedor[]> {
    let params = new HttpParams();
    if (q?.trim()) params = params.set('q', q.trim());
    if (marca?.trim()) params = params.set('marca', marca.trim());
    return this.http.get<Proveedor[]>(`${this.baseUrl}/api/proveedores`, { params });
  }

  getMarcas(q?: string, idEntidad?: number | null): Observable<Marca[]> {
    let params = new HttpParams();
    if (q?.trim()) params = params.set('q', q.trim());
    if (idEntidad != null) params = params.set('idEntidad', String(idEntidad));
    return this.http.get<Marca[]>(`${this.baseUrl}/api/marcas`, { params });
  }

  consultarProductos(filters: {
    idEntidad?: number | null;
    marca?: string;
    minClientes?: number | null;
    tipos?: string[];
    situaciones?: string[];
  }): Observable<ProductoConsultaResponse> {
    let params = new HttpParams();
    if (filters.idEntidad != null) params = params.set('idEntidad', String(filters.idEntidad));
    if (filters.marca?.trim()) params = params.set('marca', filters.marca.trim());
    if (filters.minClientes != null) params = params.set('minClientes', String(filters.minClientes));
    if (filters.tipos?.length) params = params.set('tipos', filters.tipos.join(','));
    if (filters.situaciones?.length) params = params.set('situaciones', filters.situaciones.join(','));
    return this.http.get<ProductoConsultaResponse>(`${this.baseUrl}/api/productos/consulta`, { params });
  }

  buscarPrincipales(q: string, excluirId?: number | null): Observable<ProductoPrincipal[]> {
    let params = new HttpParams().set('q', q.trim());
    if (excluirId != null) params = params.set('excluirId', String(excluirId));
    return this.http.get<ProductoPrincipal[]>(`${this.baseUrl}/api/productos/principales/buscar`, { params });
  }

  unificar(request: UnificarRequest): Observable<UnificarResponse> {
    return this.http.post<UnificarResponse>(`${this.baseUrl}/api/productos/unificar`, request);
  }
}
