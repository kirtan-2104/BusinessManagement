import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class DocumentsService {
  private readonly http = inject(HttpClient);

  downloadInvoicePdf(invoiceId: string, invoiceNumber: string): Observable<Blob> {
    return this.http.get(`/api/v1/documents/invoices/${invoiceId}/pdf`, {
      responseType: 'blob'
    });
  }

  downloadBillPdf(billId: string, billNumber: string): Observable<Blob> {
    return this.http.get(`/api/v1/documents/bills/${billId}/pdf`, {
      responseType: 'blob'
    });
  }

  triggerDownload(blob: Blob, filename: string): void {
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    window.URL.revokeObjectURL(url);
  }
}
