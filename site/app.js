// Показывает версию публикации из version.json, сгенерированного workflow.
(async () => {
  const target = document.getElementById("version");
  if (!target) {
    return;
  }

  try {
    const response = await fetch("version.json", { cache: "no-store" });
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }

    const info = await response.json();
    const commit = (info.commit || "").slice(0, 7);
    const built = info.builtAt ? new Date(info.builtAt) : null;
    const date = built && !Number.isNaN(built.valueOf())
      ? built.toLocaleDateString("ru-RU")
      : null;

    target.textContent = [
      info.ref ? `ветка ${info.ref}` : null,
      commit ? `коммит ${commit}` : null,
      date ? `обновлено ${date}` : null,
    ].filter(Boolean).join(" · ") || "версия неизвестна";
  } catch {
    target.textContent = "версия недоступна";
  }
})();
