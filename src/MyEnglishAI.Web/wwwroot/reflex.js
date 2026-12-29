// Reflex page: shows a Vietnamese sentence, counts down, then reveals the English one.
const reflex = document.querySelector("#reflex");
const cards = [...reflex.querySelectorAll(".reflex-card")];
const queue = [...cards];
const bar = reflex.querySelector("progress");
const message = reflex.querySelector(".drill-status");
const position = reflex.querySelector("[data-position]");
const [begin, reveal, again, good] = ["start", "reveal", "again", "good"].map(n => reflex.querySelector(`[data-${n}]`));
let countdown = 0;
let firstTry = 0;
const missed = new Set();

function showButtons(...visible) {
    for (const button of [begin, reveal, again, good]) button.hidden = !visible.includes(button);
    visible[0]?.focus();
}

function next() {
    cards.forEach(card => card.hidden = card !== queue[0]);
    if (queue.length === 0) {
        position.textContent = "Xong!";
        bar.hidden = true;
        message.textContent = `Bạn nói được ngay ${firstTry}/${cards.length} câu ở lần đầu.`;
        showButtons();
        reflex.querySelector("form").hidden = false;
        return;
    }
    const card = queue[0];
    card.querySelector(".answer").hidden = true;
    position.textContent = `Còn ${queue.length} câu`;
    message.textContent = "Nói to câu tiếng Anh!";
    bar.hidden = false;
    showButtons(reveal);

    // Time to think, plus time to say each word.
    const limit = 3000 + card.dataset.text.split(" ").length * 500;
    const started = performance.now();
    clearInterval(countdown);
    countdown = setInterval(() => {
        const left = 1 - (performance.now() - started) / limit;
        bar.value = Math.max(0, left * 100);
        if (left <= 0) showAnswer();
    }, 100);
}

function showAnswer() {
    clearInterval(countdown);
    bar.hidden = true;
    queue[0].querySelector(".answer").hidden = false;
    message.textContent = "Nghe mẫu và đọc lại. Bạn đã nói được chưa?";
    speakEnglish(queue[0].dataset.text, 0.95);
    showButtons(good, again);
}

begin.addEventListener("click", () => {
    reflex.querySelector("[data-cards]").hidden = false;
    next();
});
reveal.addEventListener("click", showAnswer);
good.addEventListener("click", () => {
    if (!missed.has(queue.shift())) firstTry++;
    next();
});
again.addEventListener("click", () => {
    const card = queue.shift();
    missed.add(card);
    queue.push(card);
    next();
});
window.addEventListener("pagehide", () => window.speechSynthesis?.cancel());
