import { Component, ChangeDetectorRef } from '@angular/core';
import { CommonModule} from '@angular/common'; 
import { OnInit } from '@angular/core';
import { NotaFiscal } from '../../model/nota';
import { PrintService } from '../../services/nf-imprimir'; 
import { FormsModule } from '@angular/forms';
import { NotaProdutoDto } from '../../model/nota';

@Component({
  selector: 'app-notas',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './notas.html',
  styleUrls: ['./notas.css']
  })

  export class NotasComponent implements OnInit {
  notas: NotaFiscal[] = [];

  constructor(private printService: PrintService,
              private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.carregarNotas();
  }

  carregarNotas(): void {
    this.printService.listar().subscribe({
      next: (dados) => {
      console.log('Notas recebidas:', dados);
      this.notas = dados;

      this.cdr.detectChanges();

      },
      error: (err) => alert('Erro ao carregar notas: ' + err.message)

    });
  }

  imprimirNota(nota: NotaFiscal): void {
  this.printService.imprimir(nota.id).subscribe({
    next: (arquivo: Blob) => {

      const url = window.URL.createObjectURL(arquivo);

      const a = document.createElement('a');
      a.href = url;
      a.download = `Nota_${nota.id}.pdf`;
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);

      setTimeout(() => window.URL.revokeObjectURL(url), 1000);
    },
    error: (err) => {
      console.error('Erro na ImpressaoApi:', err);
      const mensagemErro = err.status === 404 
        ? 'Serviço de impressão não encontrado.' 
        : 'Erro interno ao gerar o PDF.';
      alert(mensagemErro);
    }
  });
  }
}

