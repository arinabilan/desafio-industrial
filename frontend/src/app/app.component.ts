import { CommonModule } from '@angular/common';
import { Component, HostListener, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from './api.service';
import { Marca, ProductoConsultaItem, ProductoPrincipal, Proveedor, UnificarRequest } from './models';

interface RowVm extends ProductoConsultaItem {
  codigoNInput: string;
  destino: ProductoPrincipal | null;
  suggestions: ProductoPrincipal[];
  showSuggestions: boolean;
  searching: boolean;
  searchTimer: any;
  highlightedIndex: number;
  errorDestino: string | null;
  dropdownStyle: { [k: string]: string } | null;
}

type ToastType = 'success' | 'error' | 'info';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss'
})
export class AppComponent implements OnInit {
  private readonly api = inject(ApiService);

  // Marca
  marcaQuery = '';
  marcas: Marca[] = [];
  marcasFiltradas: Marca[] = [];
  showMarcaDropdown = false;
  marcaLoading = false;
  selectedMarca: Marca | null = null;

  // Proveedor (Supplier S)
  proveedorQuery = '';
  proveedoresSugeridos: Proveedor[] = [];
  showProveedorDropdown = false;
  proveedorLoading = false;
  proveedorTimer: any = null;
  selectedProveedor: Proveedor | null = null;

  // Filtros
  minClientes = 0;
  readonly tiposDisponibles = ['G', 'P', 'R', 'S'];
  readonly situacionesDisponibles = ['#', 'A', 'C', 'D', 'I'];
  tiposSeleccionados = new Set<string>(['G', 'P', 'R', 'S']);
  situacionesSeleccionadas = new Set<string>(['#', 'A', 'C', 'D', 'I']);

  // Grilla
  rows: RowVm[] = [];
  total = 0;
  loadingConsulta = false;
  saving = false;
  consultado = false;

  // Feedback
  toast: { type: ToastType; message: string } | null = null;
  toastTimer: any;

  ngOnInit(): void {
    this.cargarMarcasInicial();
  }

  // ---------- Marca ----------
  cargarMarcasInicial(): void {
    this.marcaLoading = true;
    this.api.getMarcas('', this.selectedProveedor?.idEntidad ?? null).subscribe({
      next: (data) => {
        this.marcas = data;
        this.filtrarMarcas();
        this.marcaLoading = false;
      },
      error: () => {
        this.marcaLoading = false;
        this.showToast('error', 'No se pudieron cargar las marcas.');
      }
    });
  }

  onMarcaFocus(): void {
    this.showProveedorDropdown = false;
    this.filtrarMarcas();
    this.showMarcaDropdown = true;
  }

  onMarcaInput(): void {
    this.selectedMarca = null;
    this.showProveedorDropdown = false;
    this.filtrarMarcas();
    this.showMarcaDropdown = true;
  }

  filtrarMarcas(): void {
    const q = this.marcaQuery.trim().toLowerCase();
    this.marcasFiltradas = this.marcas
      .filter(m => !q || m.marca.toLowerCase().includes(q))
      .slice(0, 30);
  }

  seleccionarMarca(m: Marca): void {
    this.selectedMarca = m;
    this.marcaQuery = m.marca;
    this.showMarcaDropdown = false;
  }

  limpiarMarca(): void {
    this.selectedMarca = null;
    this.marcaQuery = '';
    this.filtrarMarcas();
  }

  // ---------- Proveedor ----------
  onProveedorFocus(): void {
    this.showMarcaDropdown = false;
    this.showProveedorDropdown = true;
    this.buscarProveedores(this.proveedorQuery);
  }

  onProveedorInput(): void {
    this.selectedProveedor = null;
    this.showMarcaDropdown = false;
    this.showProveedorDropdown = true;
    this.buscarProveedoresDebounced(this.proveedorQuery);
  }

  buscarProveedoresDebounced(q: string): void {
    if (this.proveedorTimer) clearTimeout(this.proveedorTimer);
    this.proveedorTimer = setTimeout(() => this.buscarProveedores(q), 300);
  }

  buscarProveedores(q: string): void {
    const marca = this.selectedMarca?.marca || this.marcaQuery.trim() || undefined;
    this.proveedorLoading = true;
    this.api.getProveedores(q?.trim(), marca).subscribe({
      next: (data) => {
        this.proveedoresSugeridos = data;
        this.proveedorLoading = false;
      },
      error: () => {
        this.proveedoresSugeridos = [];
        this.proveedorLoading = false;
        this.showToast('error', 'No se pudieron cargar los proveedores.');
      }
    });
  }

  seleccionarProveedor(p: Proveedor): void {
    this.selectedProveedor = p;
    this.proveedorQuery = (p.abreviacion || p.razonSocial || '').trim();
    this.showProveedorDropdown = false;
    this.proveedoresSugeridos = [];
    this.cargarMarcasInicial();
  }

  limpiarProveedor(): void {
    this.selectedProveedor = null;
    this.proveedorQuery = '';
    this.proveedoresSugeridos = [];
    this.showProveedorDropdown = false;
    if (this.proveedorTimer) clearTimeout(this.proveedorTimer);
    this.cargarMarcasInicial();
  }

  // ---------- Filtros ----------
  toggleTipo(tipo: string): void {
    if (this.tiposSeleccionados.has(tipo)) this.tiposSeleccionados.delete(tipo);
    else this.tiposSeleccionados.add(tipo);
  }

  toggleSituacion(s: string): void {
    if (this.situacionesSeleccionadas.has(s)) this.situacionesSeleccionadas.delete(s);
    else this.situacionesSeleccionadas.add(s);
  }

  isTipoActivo(tipo: string): boolean { return this.tiposSeleccionados.has(tipo); }
  isSituacionActiva(s: string): boolean { return this.situacionesSeleccionadas.has(s); }

  // ---------- Consulta ----------
  buscar(): void {
    this.loadingConsulta = true;
    this.consultado = true;
    const marca = this.selectedMarca?.marca || this.marcaQuery.trim() || undefined;
    this.api.consultarProductos({
      idEntidad: this.selectedProveedor?.idEntidad ?? null,
      marca,
      minClientes: this.minClientes ?? 0,
      tipos: Array.from(this.tiposSeleccionados),
      situaciones: Array.from(this.situacionesSeleccionadas)
    }).subscribe({
      next: (res) => {
        this.total = res.total;
        this.rows = res.items.map(item => this.toRowVm(item));
        this.loadingConsulta = false;
        if (res.items.length === 0) {
          this.showToast('info', 'No se encontraron productos para los filtros seleccionados.');
        }
      },
      error: (err) => {
        this.loadingConsulta = false;
        this.showToast('error', this.extractError(err, 'Error al consultar productos.'));
      }
    });
  }

  private toRowVm(item: ProductoConsultaItem): RowVm {
    return {
      ...item,
      codigoNInput: '',
      destino: null,
      suggestions: [],
      showSuggestions: false,
      searching: false,
      searchTimer: null,
      highlightedIndex: -1,
      errorDestino: null,
      dropdownStyle: null
    };
  }

  // ---------- Autocomplete CODIGO N ----------
  posicionarDropdown(row: RowVm, inputEl: HTMLElement): void {
    const rect = inputEl.getBoundingClientRect();
    const width = Math.max(rect.width, 380);
    const maxH = 260;
    const spaceBelow = window.innerHeight - rect.bottom - 8;
    const openAbove = spaceBelow < 160 && rect.top > spaceBelow;
    const top = openAbove ? Math.max(8, rect.top - maxH - 4) : (rect.bottom + 4);
    const left = Math.min(rect.left, Math.max(8, window.innerWidth - width - 8));
    row.dropdownStyle = {
      position: 'fixed',
      top: `${top}px`,
      left: `${left}px`,
      width: `${width}px`,
      maxHeight: `${maxH}px`,
      zIndex: '10050'
    };
  }

  onCodigoNInput(row: RowVm, inputEl?: HTMLElement): void {
    row.destino = null;
    row.errorDestino = null;
    row.highlightedIndex = -1;
    if (inputEl) this.posicionarDropdown(row, inputEl);
    const q = row.codigoNInput.trim();
    if (row.searchTimer) clearTimeout(row.searchTimer);
    if (!q) {
      row.suggestions = [];
      row.showSuggestions = false;
      row.searching = false;
      return;
    }
    row.searching = true;
    row.showSuggestions = true;
    row.searchTimer = setTimeout(() => this.buscarSugerencias(row), 300);
  }

  buscarSugerencias(row: RowVm): void {
    const q = row.codigoNInput.trim();
    if (!q) {
      row.searching = false;
      row.suggestions = [];
      row.showSuggestions = false;
      return;
    }
    this.api.buscarPrincipales(q, row.idProducto).subscribe({
      next: (res) => {
        // No permitir el mismo producto
        row.suggestions = res.filter(s => s.idProducto !== row.idProducto);
        row.showSuggestions = true;
        row.searching = false;
        row.highlightedIndex = row.suggestions.length > 0 ? 0 : -1;
        if (row.suggestions.length === 0) {
          row.errorDestino = 'Sin coincidencias para CODIGO N.';
        }
      },
      error: () => {
        row.searching = false;
        row.suggestions = [];
        row.showSuggestions = false;
        row.errorDestino = 'Error al buscar códigos principales.';
      }
    });
  }

  onCodigoNFocus(row: RowVm, inputEl?: HTMLElement): void {
    this.showMarcaDropdown = false;
    this.showProveedorDropdown = false;
    this.rows.forEach(r => { if (r !== row) r.showSuggestions = false; });
    if (inputEl) this.posicionarDropdown(row, inputEl);
    if (row.suggestions.length > 0) {
      row.showSuggestions = true;
    } else if (row.codigoNInput.trim() && !row.destino) {
      this.onCodigoNInput(row, inputEl);
    }
  }

  seleccionarDestino(row: RowVm, p: ProductoPrincipal): void {
    if (p.idProducto === row.idProducto) {
      row.errorDestino = 'No se puede unificar un producto consigo mismo.';
      return;
    }
    row.destino = p;
    row.codigoNInput = p.codigo ?? '';
    row.showSuggestions = false;
    row.suggestions = [];
    row.errorDestino = null;
  }

  limpiarDestino(row: RowVm): void {
    row.destino = null;
    row.codigoNInput = '';
    row.suggestions = [];
    row.showSuggestions = false;
    row.errorDestino = null;
    if (row.searchTimer) clearTimeout(row.searchTimer);
  }

  onCodigoNKeydown(event: KeyboardEvent, row: RowVm): void {
    if (!row.showSuggestions || row.suggestions.length === 0) return;
    if (event.key === 'ArrowDown') {
      event.preventDefault();
      row.highlightedIndex = Math.min(row.highlightedIndex + 1, row.suggestions.length - 1);
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      row.highlightedIndex = Math.max(row.highlightedIndex - 1, 0);
    } else if (event.key === 'Enter') {
      event.preventDefault();
      const sel = row.suggestions[row.highlightedIndex];
      if (sel) this.seleccionarDestino(row, sel);
    } else if (event.key === 'Escape') {
      row.showSuggestions = false;
    }
  }

  filasListasParaUnificar(): RowVm[] {
    return this.rows.filter(r => !!r.destino && !!r.idEntidad && r.destino.idProducto !== r.idProducto);
  }

  get puedeGuardar(): boolean {
    return !this.saving && this.filasListasParaUnificar().length > 0;
  }

  // ---------- Guardar ----------
  guardar(): void {
    const filas = this.filasListasParaUnificar();
    if (filas.length === 0) {
      this.showToast('info', 'No hay filas con CODIGO N válido asignado para unificar.');
      return;
    }

    const detalle = filas
      .slice(0, 8)
      .map(f => `- ${f.codigo} (${f.idProducto}) -> ${f.destino?.codigo} (${f.destino?.idProducto})`)
      .join('\n');
    const extra = filas.length > 8 ? `\n... y ${filas.length - 8} más.` : '';
    const ok = window.confirm(
      `Se unificarán ${filas.length} producto(s).\n\n${detalle}${extra}\n\nEsta acción es transaccional en BD. ¿Continuar?`
    );
    if (!ok) return;

    const payload: UnificarRequest = {
      unificaciones: filas.map(f => ({
        idProductoOrigen: f.idProducto,
        idEntidadOrigen: f.idEntidad as number,
        idProductoDestino: f.destino!.idProducto
      }))
    };

    this.saving = true;
    this.api.unificar(payload).subscribe({
      next: (res) => {
        this.saving = false;
        if (res.totalFallidos > 0 && res.totalExitosos === 0) {
          const detalleError = res.resultados?.[0]?.detalle || res.mensaje;
          this.showToast('error', `No se aplicaron cambios: ${detalleError}`);
          return;
        }
        this.showToast('success', `${res.mensaje} Procesados: ${res.totalProcesados}, exitosos: ${res.totalExitosos}.`);
        this.buscar(); // refresco automático
      },
      error: (err) => {
        this.saving = false;
        this.showToast('error', this.extractError(err, 'Error al unificar productos.'));
      }
    });
  }

  // ---------- Utilidades ----------
  destinoLabel(row: RowVm): string {
    if (!row.destino) return '';
    const prov = row.destino.proveedor ? `[${row.destino.proveedor}] ` : '';
    return `${prov}${row.destino.producto ?? ''}`.trim();
  }

  showToast(type: ToastType, message: string): void {
    this.toast = { type, message };
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => { this.toast = null; }, 5000);
  }

  cerrarToast(): void {
    this.toast = null;
    if (this.toastTimer) clearTimeout(this.toastTimer);
  }

  private extractError(err: any, fallback: string): string {
    const e = err?.error;
    if (typeof e === 'string' && e.trim()) return e;
    if (e?.mensaje) return e.mensaje;
    if (e?.detail) return e.detail;
    if (e?.title) return e.title;
    if (err?.message) return err.message;
    return fallback;
  }

  @HostListener('document:click')
  onDocumentClick(): void {
    // Cierra dropdowns de filtros al hacer click fuera (los de fila se manejan con blur delay)
    this.showMarcaDropdown = false;
    this.showProveedorDropdown = false;
    this.rows.forEach(r => (r.showSuggestions = false));
  }

  onTableScroll(): void {
    this.rows.forEach(r => (r.showSuggestions = false));
  }

  // Evita que click dentro del control cierre el dropdown por el HostListener
  stopProp(event: Event): void {
    event.stopPropagation();
  }

  trackByProducto(_: number, row: RowVm): number {
    return row.idProducto;
  }
}
