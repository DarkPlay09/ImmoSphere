import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-management-layout',
  standalone: true,
  imports: [],
  templateUrl: './management-layout.component.html',
  styleUrl: './management-layout.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagementLayoutComponent {}
