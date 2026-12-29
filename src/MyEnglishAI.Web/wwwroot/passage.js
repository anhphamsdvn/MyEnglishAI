// Memorizing page: hides more and more of the text, one level at a time.
const passage = document.querySelector("#passage");
const items = [...passage.querySelectorAll("[data-text]")];
const passageStatus = passage.querySelector(".drill-status");
const levelButtons = [...passage.querySelectorAll("[data-level]")];
const pieces = items.map(item => [...item.querySelectorAll(".passage-text > *")]
    .map(element => ({ element, text: element.textContent, stressed: element.tagName === "STRONG" })));
const voiceRecorder = createRecorder(passage, message => passageStatus.textContent = message,
    () => window.speechSynthesis?.cancel());
let level = "full";

const blank = word => "_".repeat(word.length);
const masks = {
    full: word => word,
    key: (word, stressed) => stressed ? blank(word) : word,
    first: word => word[0] + blank(word.slice(1)),
    none: blank,
};

function render(index, shownLevel) {
    for (const { element, text, stressed } of pieces[index])
        element.textContent = text.replace(/[\w']+/g, word => masks[shownLevel](word, stressed));
}

for (const button of levelButtons) {
    button.addEventListener("click", () => {
        level = button.dataset.level;
        for (const other of levelButtons) {
            other.classList.toggle("active", other === button);
            other.setAttribute("aria-pressed", other === button);
        }
        items.forEach((item, i) => {
            render(i, level);
            item.querySelector("[data-peek]").hidden = level === "full";
            item.querySelector("[data-peek]").textContent = "Xem câu";
        });
        if (level === "none") {
            passageStatus.textContent = "Nói cả đoạn theo nghĩa tiếng Việt. Nói được hết thì bấm Hoàn thành.";
            passage.querySelector("form").hidden = false;
        }
    });
}

items.forEach((item, i) => item.querySelector("[data-peek]").addEventListener("click", event => {
    const show = event.target.textContent === "Xem câu";
    render(i, show ? "full" : level);
    event.target.textContent = show ? "Ẩn câu" : "Xem câu";
}));

for (const button of passage.querySelectorAll("[data-play]")) {
    button.addEventListener("click", () => {
        voiceRecorder.finish();
        speakEnglish(items.map(item => item.dataset.text), Number(button.dataset.play));
    });
}
passage.querySelector("[data-stop]").addEventListener("click", () => window.speechSynthesis?.cancel());
window.addEventListener("pagehide", () => window.speechSynthesis?.cancel());
