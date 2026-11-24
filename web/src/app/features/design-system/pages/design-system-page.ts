import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { Alert } from '@shared/ui/alert/alert';
import { Avatar } from '@shared/ui/avatar/avatar';
import { Badge, type BadgeTone } from '@shared/ui/badge/badge';
import { BookingSummary, SummaryRow } from '@shared/ui/booking-summary/booking-summary';
import { Button, type ButtonSize, type ButtonVariant } from '@shared/ui/button/button';
import { CarCard } from '@shared/ui/car-card/car-card';
import { CheckItem } from '@shared/ui/check-item/check-item';
import { Checkbox } from '@shared/ui/checkbox/checkbox';
import { FeatureItem, KeyValue, MetricCard, SpecTile } from '@shared/ui/content/content';
import {
  CellDef,
  CellStack,
  DataTable,
  type DataTableColumn,
} from '@shared/ui/data-table/data-table';
import { ConfirmDialog } from '@shared/ui/dialog/confirm-dialog';
import { FiltersPanel } from '@shared/ui/filters-panel/filters-panel';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { Icon } from '@shared/ui/icon/icon';
import { IconButton } from '@shared/ui/icon-button/icon-button';
import { ICON_NAMES } from '@shared/ui/icon/icon-name';
import { Logo } from '@shared/ui/logo/logo';
import { PageHeader, SectionHeader } from '@shared/ui/page-header/page-header';
import { Pagination } from '@shared/ui/pagination/pagination';
import { ReservationCard } from '@shared/ui/reservation-card/reservation-card';
import { SearchBar, SearchBarSeparator, SearchField } from '@shared/ui/search-bar/search-bar';
import { LevelSlider } from '@shared/ui/slider/level-slider';
import { RangeSlider } from '@shared/ui/slider/range-slider';
import { SpecItem } from '@shared/ui/spec-item/spec-item';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import {
  CarStatus,
  ReservationStatus,
  type CarStatusName,
  type ReservationStatusName,
} from '@shared/ui/status/status';
import { Stepper } from '@shared/ui/stepper/stepper';
import { TabLink, TabNav } from '@shared/ui/tabs/tab-nav';
import { Tab, Tabs } from '@shared/ui/tabs/tabs';
import { Timeline, TimelineItem } from '@shared/ui/timeline/timeline';
import { Toggle } from '@shared/ui/toggle/toggle';
import { ToastService } from '@shared/ui/toast/toast';
import type { SortState } from '@shared/util/paging/page';

interface SampleRow {
  readonly number: string;
  readonly customer: string;
  readonly email: string;
  readonly car: string;
  readonly status: ReservationStatusName;
  readonly total: string;
}

/**
 * Preview of every design system component with its variants (route `/_ds`, development only), to compare with the
 * Figma page "00 · Design System" and to check the keyboard and screen reader behaviour by hand.
 */
@Component({
  selector: 'app-design-system-page',
  imports: [
    Alert,
    Avatar,
    Badge,
    BookingSummary,
    Button,
    CarCard,
    CarStatus,
    CellDef,
    CellStack,
    CheckItem,
    Checkbox,
    DataTable,
    EmptyState,
    ErrorState,
    FeatureItem,
    FieldControl,
    FiltersPanel,
    FormField,
    Icon,
    IconButton,
    KeyValue,
    LevelSlider,
    Logo,
    MetricCard,
    PageHeader,
    Pagination,
    RangeSlider,
    ReactiveFormsModule,
    ReservationCard,
    ReservationStatus,
    SearchBar,
    SearchBarSeparator,
    SearchField,
    SectionHeader,
    Skeleton,
    SpecItem,
    SpecTile,
    Stepper,
    SummaryRow,
    Tab,
    TabLink,
    TabNav,
    Tabs,
    Timeline,
    TimelineItem,
    Toggle,
    TranslocoPipe,
  ],
  templateUrl: './design-system-page.html',
  styleUrl: './design-system-page.scss',
})
export class DesignSystemPage {
  private readonly confirmDialog = inject(ConfirmDialog);
  private readonly toasts = inject(ToastService);
  private readonly transloco = inject(TranslocoService);

  protected readonly icons = ICON_NAMES;
  protected readonly variants: readonly ButtonVariant[] = [
    'primary',
    'secondary',
    'ghost',
    'dark',
    'danger',
    'inverse',
  ];
  protected readonly sizes: readonly ButtonSize[] = ['sm', 'md', 'lg'];
  protected readonly tones: readonly BadgeTone[] = [
    'success',
    'warning',
    'danger',
    'info',
    'neutral',
    'brand',
    'violet',
  ];
  protected readonly reservationStatuses: readonly ReservationStatusName[] = [
    'PendingPayment',
    'Confirmed',
    'CarIssued',
    'LateReturn',
    'Completed',
    'Cancelled',
    'NoShow',
  ];
  protected readonly carStatuses: readonly CarStatusName[] = [
    'Available',
    'Reserved',
    'Rented',
    'LateReturn',
    'Unavailable',
    'Retired',
  ];

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    category: [''],
    note: [''],
    disabled: [{ value: '', disabled: true }],
    pickupDate: ['2026-11-20'],
    pickupTime: ['10:00'],
    terms: [false, Validators.requiredTrue],
    available: [true],
    price: [{ min: 100, max: 300 }],
    level: [75],
  });

  protected readonly tab = signal<string | null>('active');
  protected readonly page = signal(1);
  protected readonly loadingButton = signal(false);
  protected readonly tableLoading = signal(false);
  protected readonly sort = signal<SortState | null>({ field: 'number', direction: 'asc' });

  protected readonly columns: readonly DataTableColumn[] = [
    { key: 'number', label: this.text('table.number'), sortable: true },
    { key: 'customer', label: this.text('table.customer') },
    { key: 'car', label: this.text('table.car') },
    { key: 'status', label: this.text('table.status') },
    { key: 'total', label: this.text('table.total'), align: 'end', sortable: true },
    { key: 'actions', label: this.text('table.actions'), align: 'end', hideLabel: true },
  ];

  protected readonly rows: readonly SampleRow[] = [
    {
      number: 'R-2026-000121',
      customer: 'Jan Kowalski',
      email: 'jan.kowalski@example.com',
      car: 'Toyota Corolla',
      status: 'Confirmed',
      total: '477 zł',
    },
    {
      number: 'R-2026-000122',
      customer: 'Anna Nowak',
      email: 'anna.nowak@example.com',
      car: 'Skoda Octavia',
      status: 'LateReturn',
      total: '597 zł',
    },
  ];

  private text(key: string): string {
    return this.transloco.translate(`designSystem.${key}`);
  }

  protected submit(): void {
    this.form.markAllAsTouched();
  }

  protected simulateLoading(): void {
    this.loadingButton.set(true);
    setTimeout(() => this.loadingButton.set(false), 1500);
  }

  protected async confirm(): Promise<void> {
    const confirmed = await this.confirmDialog.open({
      title: this.text('dialog.title'),
      message: this.text('dialog.message'),
      tone: 'danger',
    });
    this.toasts.show(
      this.text(confirmed ? 'dialog.confirmed' : 'dialog.cancelled'),
      confirmed ? 'success' : 'info',
    );
  }

  protected toast(): void {
    this.toasts.success(this.text('toast'));
  }
}
