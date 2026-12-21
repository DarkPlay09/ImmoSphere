import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import type { DocumentAdditionnelBienResponseDto } from '../../data-access/property-detail-response.model';

@Component({
  selector: 'app-property-additional-documents',
  imports: [TranslatePipe],
  templateUrl: './property-additional-documents.component.html',
  styleUrl: './property-additional-documents.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyAdditionalDocumentsComponent {
  readonly documents = input.required<readonly DocumentAdditionnelBienResponseDto[]>();

  formatSize(sizeInBytes: number): string {
    if (sizeInBytes < 1024) return `${sizeInBytes} o`;
    if (sizeInBytes < 1024 * 1024) return `${Math.ceil(sizeInBytes / 1024)} Ko`;
    return `${(sizeInBytes / (1024 * 1024)).toFixed(1).replace('.0', '')} Mo`;
  }
}
