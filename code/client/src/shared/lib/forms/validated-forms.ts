import { FormsModule } from '@angular/forms';
import { FieldErrorsDirective } from './field-errors.directive';
import { FieldRulesDirective } from './field-rules.directive';

export const VALIDATED_FORMS = [
  FormsModule,
  FieldErrorsDirective,
  FieldRulesDirective,
] as const;
