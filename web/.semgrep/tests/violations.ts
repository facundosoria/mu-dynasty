// One violation per rule: `semgrep.sh` of the workflow expects every rule to fire here.
// Never compiled, linted or imported.
declare const sanitizer: { bypassSecurityTrustHtml(value: string): unknown };
declare const element: { innerHTML: string };
declare const request: { originalUrl: string; query: { next: string } };
declare const response: { redirect(target: string): void };
declare const form: { password: string };

sanitizer.bypassSecurityTrustHtml('<b></b>');
element.innerHTML = '<b></b>';
console.log('form', form.password);
void fetch(`https://api.example${request.originalUrl}`);
response.redirect(request.query.next);
// http://insecure.example/page
export const template = '<div [innerHTML]="body"></div>';
