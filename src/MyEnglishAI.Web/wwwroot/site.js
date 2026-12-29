// Reads English text aloud with the browser's own American English voice. Several texts are read one by one.
function speakEnglish(texts, rate) {
    if (!window.speechSynthesis) return;
    speechSynthesis.cancel();
    for (const text of [texts].flat()) speechSynthesis.speak(createUtterance(text, rate));
}

function createUtterance(text, rate) {
    const utterance = new SpeechSynthesisUtterance(text);
    utterance.lang = "en-US";
    utterance.rate = rate;
    const voices = speechSynthesis.getVoices().filter(v => v.lang.replace("_", "-") === "en-US");
    const voice = voices.find(v => /natural|google/i.test(v.name)) ?? voices[0];
    if (voice) utterance.voice = voice;
    return utterance;
}

document.addEventListener("click", event => {
    const button = event.target.closest("[data-speak]");
    if (!button) return;
    event.preventDefault(); // a button inside <summary> must not open or close the row
    speakEnglish(button.dataset.speak, Number(button.dataset.rate ?? 0.95));
});

document.addEventListener("submit", event => {
    const form = event.target;
    if (form.dataset.confirm && !confirm(form.dataset.confirm)) {
        event.preventDefault();
        return;
    }
    if (form.dataset.busy) {
        const button = form.querySelector("button");
        button.disabled = true;
        button.textContent = form.dataset.busy;
    }
});

// Alphabet page: spells a name, word or email letter by letter.
const spellOut = document.querySelector("#spell-out");
if (spellOut) {
    const symbols = { "@": "at", ".": "dot", "-": "dash", "_": "underscore" };
    const names = new Map([...document.querySelectorAll("[data-letter]")].map(e => [e.dataset.letter, e.dataset.ipa]));
    spellOut.querySelector("form").addEventListener("submit", event => {
        event.preventDefault();
        // English has no Vietnamese accents: "Nguyễn" is spelled N-G-U-Y-E-N.
        const plain = spellOut.querySelector("input").value
            .normalize("NFD").replace(/[\u0300-\u036f]/g, "").replace(/đ/gi, "d").toUpperCase();
        const characters = [...plain].filter(c => names.has(c) || symbols[c] || /[0-9]/.test(c));
        spellOut.querySelector("ol").replaceChildren(...characters.map(c => {
            const item = document.createElement("li");
            const letter = document.createElement("strong");
            const name = document.createElement("span");
            letter.textContent = c;
            name.className = "ipa";
            name.textContent = names.get(c) ?? symbols[c] ?? "";
            item.append(letter, name);
            return item;
        }));
        speakEnglish(characters.map(c => symbols[c] ?? c), 0.8);
    });
}

const chat = document.querySelector(".chat");
if (chat) chat.scrollTop = chat.scrollHeight;
