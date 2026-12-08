import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { CookieNotice } from '@core/layout/cookie-notice';
import { ToastOutlet } from '@shared/ui/toast/toast';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, ToastOutlet, CookieNotice],
  templateUrl: './app.html',
})
export class App {}
