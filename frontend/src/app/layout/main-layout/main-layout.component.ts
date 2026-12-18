import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { SchoolFooterComponent } from '../school-footer/school-footer.component';
import { FooterComponent } from '../footer/footer.component';
import { NavbarComponent } from '../header/navbar/navbar.component';
import { PublicationExitDialogComponent } from '../../features/publish-property/components/publication-exit-dialog.component';

@Component({
  selector: 'app-main-layout',
  standalone: true,
  imports: [NavbarComponent, FooterComponent, SchoolFooterComponent, RouterOutlet, PublicationExitDialogComponent],
  templateUrl: './main-layout.component.html',
  styleUrl: './main-layout.component.scss',
})
export class MainLayoutComponent {}
