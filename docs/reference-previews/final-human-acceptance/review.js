"use strict";
const key = "lighthouse-final-human-acceptance-v1";
const choices = ["Not reviewed", "Pass", "Needs correction", "Approved with minor limitation"];
let review = { reviewer: "", decisions: {} };
try {
    const saved = JSON.parse(localStorage.getItem(key) || "null");
    if (saved && saved.decisions) review = saved;
} catch {}
const reviewer = document.querySelector("#reviewer");
reviewer.value = review.reviewer;
const rows = evidence.flatMap(section => section.rows);

function make(tag, parent, text) {
    const element = document.createElement(tag);
    if (text) element.textContent = text;
    parent.append(element);
    return element;
}

function save() {
    review.reviewer = reviewer.value;
    const count = rows.filter(row => choices.slice(1).includes(review.decisions[row.id]?.status)).length;
    document.querySelector("#progress").textContent = `${count} of ${rows.length} criteria decided`;
    try { localStorage.setItem(key, JSON.stringify(review)); } catch {}
}

function link(parent, path, text) {
    make("a", parent, text).href = path;
}

for (const section of evidence) {
    link(document.querySelector("#sections"), "#" + section.id, section.title);
    const block = make("section", document.querySelector("#review"));
    block.id = section.id;
    make("h2", block, section.title);
    const cards = make("div", block);
    cards.className = "rows";
    for (const row of section.rows) {
        const card = make("article", cards);
        make("h3", card, row.title);
        make("p", card, row.inspect);
        make("small", card, row.source);
        for (const file of row.media) {
            const figure = make("figure", card);
            const caption = make("figcaption", figure, file.label);
            const extension = file.path.split(".").pop().toLowerCase();
            if (["mp4", "webm", "wav", "m4a", "mp3"].includes(extension)) {
                const player = make(["mp4", "webm"].includes(extension) ? "video" : "audio", figure);
                player.src = file.path;
                player.controls = true;
                player.preload = "none";
                player.setAttribute("aria-label", file.label);
            } else if (["jpg", "jpeg", "png"].includes(extension)) {
                const image = make("img", figure);
                image.src = file.path;
                image.alt = file.label;
                image.loading = "lazy";
            }
            link(caption, file.path, " Open file");
        }
        make("p", card, row.limit);
        if (row.test) link(make("p", card), row.test, "Functional evidence");
        const decision = make("select", make("label", card, row.kind === "audio" ? "Audio decision" : "Visual / playtest decision"));
        for (const choice of choices) make("option", decision, choice);
        const notes = make("textarea", make("label", card, "Notes"));
        const prior = review.decisions[row.id];
        decision.value = choices.includes(prior?.status) ? prior.status : choices[0];
        notes.value = prior?.notes || "";
        const changed = () => {
            review.decisions[row.id] = { status: decision.value, notes: notes.value };
            save();
        };
        decision.addEventListener("change", changed);
        notes.addEventListener("input", changed);
    }
}
reviewer.addEventListener("input", save);
document.querySelector("#export").addEventListener("click", () => {
    save();
    const data = { reviewer: review.reviewer, exportedAt: new Date().toISOString(),
        criteria: rows.map(({ id, title, kind }) => ({
            id, title, kind, status: review.decisions[id]?.status || choices[0],
            notes: review.decisions[id]?.notes || ""
        })) };
    const url = URL.createObjectURL(new Blob([JSON.stringify(data, null, 2)], { type: "application/json" }));
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = "lighthouse-human-review.json";
    anchor.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
});
save();
