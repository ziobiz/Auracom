export default function RootPage() {
  return (
    <div className="flex min-h-screen flex-col items-center justify-center gap-3 p-8 text-sm">
      <meta httpEquiv="refresh" content="0;url=/login/" />
      <a className="font-semibold text-gray-700" href="/login/">
        Auricism Ops →
      </a>
    </div>
  );
}
