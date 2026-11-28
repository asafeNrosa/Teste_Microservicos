import { Component, inject } from '@angular/core';
import { NotificacaoService } from '../core/notificacao.service';

@Component({
  selector: 'app-toasts',
  template: `
    <div class="toast-container position-fixed bottom-0 end-0 p-3" aria-live="polite">
      @for (aviso of avisos.avisos(); track aviso.id) {
        <div
          class="toast show align-items-center border-0"
          [class.text-bg-success]="aviso.tipo === 'sucesso'"
          [class.text-bg-danger]="aviso.tipo === 'erro'"
          role="alert"
        >
          <div class="d-flex">
            <div class="toast-body">
              <i class="bi me-2" [class.bi-check-circle]="aviso.tipo === 'sucesso'" [class.bi-exclamation-triangle]="aviso.tipo === 'erro'"></i>
              {{ aviso.texto }}
            </div>
            <button type="button" class="btn-close btn-close-white me-2 m-auto" aria-label="Fechar" (click)="avisos.fechar(aviso.id)"></button>
          </div>
        </div>
      }
    </div>
  `,
})
export class Toasts {
  protected readonly avisos = inject(NotificacaoService);
}
