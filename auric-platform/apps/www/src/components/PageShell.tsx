export function PageShell({
  title,
  children,
}: {
  title: string;
  children: React.ReactNode;
}) {
  return (
    <div className="container-page py-10 sm:py-14">
      <h1 className="text-2xl font-bold text-[var(--ink)] sm:text-3xl">{title}</h1>
      <div className="mt-6 space-y-4 text-sm leading-relaxed text-[var(--muted)] sm:text-base">
        {children}
      </div>
    </div>
  );
}
