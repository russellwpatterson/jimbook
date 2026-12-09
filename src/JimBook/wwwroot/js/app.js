const API = "/api/posts";

const form = document.getElementById("post-form");
const input = document.getElementById("post-text");
const error = document.getElementById("error");
const list = document.getElementById("posts");
const template = document.getElementById("post-template");

function showError(message) {
    error.textContent = message;
    error.hidden = false;
}

function clearError() {
    error.hidden = true;
    error.textContent = "";
}

/** Calls the API and returns the parsed JSON body, or null when there is none. */
async function request(url, options) {
    let response;
    try {
        response = await fetch(url, options);
    } catch {
        throw new Error("Couldn't reach JimBook™. Is the server running?");
    }

    const isJson = response.headers.get("content-type")?.includes("json");
    const body = isJson ? await response.json() : null;

    if (!response.ok) {
        const detail = body?.errors?.text?.[0];
        throw new Error(detail ?? `Something went wrong (${response.status}).`);
    }

    return body;
}

function buildPost(post) {
    const item = template.content.firstElementChild.cloneNode(true);
    item.dataset.id = post.id;
    // textContent, never innerHTML: post text is whatever somebody typed.
    item.querySelector(".post-text").textContent = post.text;
    item.querySelector('[data-vote="sogood"] .count').textContent = post.soGoods;
    item.querySelector('[data-vote="notsogood"] .count').textContent = post.notSoGoods;
    return item;
}

async function loadPosts() {
    try {
        const posts = await request(API);
        // Prepend, so a post written while this was loading stays, after the older ones.
        list.prepend(...posts.map(buildPost));
    } catch (e) {
        showError(e.message);
    }
}

form.addEventListener("submit", async (event) => {
    event.preventDefault();

    const text = input.value.trim();
    if (text === "") {
        showError("Please enter a valid JimBook™ post!");
        input.focus();
        return;
    }

    const submit = form.querySelector("button");
    submit.disabled = true;
    try {
        const post = await request(API, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ text }),
        });
        list.append(buildPost(post));
        input.value = "";
        clearError();
    } catch (e) {
        showError(e.message);
    } finally {
        submit.disabled = false;
        input.focus();
    }
});

list.addEventListener("click", async (event) => {
    const button = event.target.closest("button[data-vote]");
    if (!button) {
        return;
    }

    const id = button.closest(".post").dataset.id;
    try {
        await request(`${API}/${id}/${button.dataset.vote}`, { method: "POST" });
        const count = button.querySelector(".count");
        count.textContent = Number(count.textContent) + 1;
        clearError();
    } catch (e) {
        showError(e.message);
    }
});

loadPosts();
