// Crazy English page: plays each sentence in rounds and leaves time for the learner to repeat it aloud.
const drill = document.querySelector("#drill");
const lines = [...drill.querySelectorAll(".drill-line")];
const roundItems = [...drill.querySelectorAll(".rounds li")];
const status = drill.querySelector(".drill-status");
const startButton = drill.querySelector("[data-start]");
const previousButton = drill.querySelector("[data-previous]");
const nextButton = drill.querySelector("[data-next]");
const rates = [0.6, 0.95, 1.25];
const breathRepeats = 3;

let current = 0;
let run = 0; // changing it stops the rounds that are playing
const recorder = createRecorder(drill, message => status.textContent = message, () => stop(""));

const wait = ms => new Promise(resolve => setTimeout(resolve, ms));

// Resolves with the reading time. The timer covers browsers that have no voice or never report the end.
function speakAndWait(text, rate) {
    const estimate = (600 + text.length * 75) / rate;
    if (!window.speechSynthesis) return wait(estimate).then(() => estimate);
    return new Promise(resolve => {
        const started = performance.now();
        const done = () => { clearTimeout(timer); resolve(Math.min(performance.now() - started, estimate)); };
        const timer = setTimeout(done, estimate * 2 + 2000);
        const utterance = createUtterance(text, rate);
        utterance.onend = utterance.onerror = done;
        speechSynthesis.cancel();
        speechSynthesis.speak(utterance);
    });
}

function markRound(index) {
    roundItems.forEach((item, i) => item.classList.toggle("active", i === index));
}

function stop(message) {
    run++;
    window.speechSynthesis?.cancel();
    markRound(-1);
    startButton.textContent = "Bắt đầu";
    status.textContent = message;
}

async function start() {
    recorder.finish();
    const mine = ++run;
    const text = lines[current].dataset.text;
    startButton.textContent = "Dừng";
    let naturalTime = 0;
    for (const [i, rate] of rates.entries()) {
        markRound(i);
        status.textContent = "Nghe mẫu";
        const time = await speakAndWait(text, rate);
        if (mine !== run) return;
        if (rate === 0.95) naturalTime = time;
        status.textContent = "Đến lượt bạn, đọc thật to!";
        await wait(time * 1.2 + 800);
        if (mine !== run) return;
    }
    markRound(rates.length);
    status.textContent = `Hít sâu, đọc ${breathRepeats} lần trong một hơi!`;
    await wait(naturalTime * breathRepeats + 2000);
    if (mine !== run) return;
    stop(current === lines.length - 1 ? "Xong câu cuối. Bạn đã luyện hết bài!" : "Tốt lắm! Lặp lại hoặc sang câu sau.");
    if (current === lines.length - 1) drill.querySelector("form").hidden = false;
}

function show(index) {
    recorder.discard();
    stop('Bấm "Bắt đầu" rồi đọc theo thật to.');
    current = index;
    lines.forEach((line, i) => line.hidden = i !== index);
    drill.querySelector("[data-position]").textContent = `Câu ${index + 1}/${lines.length}`;
    previousButton.disabled = index === 0;
    nextButton.disabled = index === lines.length - 1;
}

startButton.addEventListener("click", () => startButton.textContent === "Dừng" ? stop("Đã dừng.") : start());
previousButton.addEventListener("click", () => show(current - 1));
nextButton.addEventListener("click", () => show(current + 1));
window.addEventListener("pagehide", () => window.speechSynthesis?.cancel());
