(() => {
    const form = document.getElementById('squad-form');
    if (!form) return;

    const cards = [...form.querySelectorAll('.player-option')];
    const captainInput = document.getElementById('captain-id');
    const viceInput = document.getElementById('vice-id');
    const nameInput = document.getElementById('TeamName');
    const guidance = document.getElementById('squad-guidance');
    const saveButton = document.getElementById('save-squad');
    const positions = ['Forward', 'Midfielder', 'Defender', 'Goalkeeper'];
    const budget = Number(form.dataset.budget);
    const squadSize = Number(form.dataset.size);
    const maxPerTeam = Number(form.dataset.maxTeam);

    function selectedCards() {
        return cards.filter(card => card.querySelector('input[type="checkbox"]').checked);
    }

    function makeElement(tag, className, text) {
        const element = document.createElement(tag);
        element.className = className;
        if (text !== undefined) element.textContent = text;
        return element;
    }

    function renderPick(source) {
        const item = makeElement('div', 'pitch-player');
        const badge = makeElement('span', 'pitch-player-badge', source.dataset.teamShort || 'FC');
        badge.style.setProperty('--team-color', source.dataset.teamColor || '#28c7be');
        item.append(badge);
        item.append(makeElement('span', 'pitch-player-name', source.dataset.playerName));
        item.append(makeElement('span', 'pitch-player-price', `${Number(source.dataset.price).toFixed(1)} cr`));

        const actions = makeElement('span', 'pitch-player-actions');
        for (const [label, input, other] of [['C', captainInput, viceInput], ['V', viceInput, captainInput]]) {
            const button = makeElement('button', 'captain-choice', label);
            button.type = 'button';
            button.title = `${label === 'C' ? 'Captain' : 'Vice-captain'}: ${source.dataset.playerName}`;
            button.setAttribute('aria-label', `Set ${source.dataset.playerName} as ${label === 'C' ? 'captain' : 'vice-captain'}`);
            button.setAttribute('aria-pressed', String(input.value === source.dataset.playerId));
            if (input.value === source.dataset.playerId) button.classList.add('is-active');
            button.addEventListener('click', () => {
                input.value = source.dataset.playerId;
                if (other.value === input.value) other.value = '0';
                update();
            });
            actions.append(button);
        }
        const remove = makeElement('button', 'remove-pick', '×');
        remove.type = 'button';
        remove.setAttribute('aria-label', `Remove ${source.dataset.playerName}`);
        remove.addEventListener('click', () => {
            source.querySelector('input[type="checkbox"]').checked = false;
            update();
        });
        actions.append(remove);
        item.append(actions);
        return item;
    }

    function update() {
        const picked = selectedCards();
        const pickedIds = new Set(picked.map(card => card.dataset.playerId));
        if (!pickedIds.has(captainInput.value)) captainInput.value = '0';
        if (!pickedIds.has(viceInput.value)) viceInput.value = '0';

        const spent = picked.reduce((sum, card) => sum + Number(card.dataset.price), 0);
        const left = budget - spent;
        document.getElementById('count').textContent = picked.length;
        document.getElementById('spent').textContent = spent.toFixed(1);
        const leftElement = document.getElementById('left');
        leftElement.textContent = left.toFixed(1);
        leftElement.classList.toggle('is-over', left < 0);

        for (const card of cards) card.classList.toggle('is-selected', pickedIds.has(card.dataset.playerId));

        const errors = [];
        if (picked.length !== squadSize) errors.push(`Pick ${squadSize} players (${picked.length} selected).`);
        for (const position of positions) {
            const group = picked.filter(card => card.dataset.position === position);
            const limit = Number(form.dataset[`limit${position}`]);
            document.getElementById(`c-${position}`).textContent = group.length;
            if (group.length !== limit) errors.push(`${position}: ${group.length} of ${limit} selected.`);
            const line = form.querySelector(`[data-pitch-position="${position}"]`);
            line.replaceChildren(...group.map(renderPick));
            for (let i = group.length; i < limit; i++) line.append(makeElement('div', 'pitch-empty-slot', '+'));
        }
        if (left < 0) errors.push(`Your squad is ${Math.abs(left).toFixed(1)} credits over budget.`);
        const teamCounts = new Map();
        for (const card of picked) teamCounts.set(card.dataset.teamId, (teamCounts.get(card.dataset.teamId) || 0) + 1);
        if ([...teamCounts.values()].some(count => count > maxPerTeam)) errors.push(`Choose no more than ${maxPerTeam} players from one team.`);
        if (picked.some(card => card.dataset.active !== 'true')) errors.push('Remove unavailable players.');
        if (!captainInput.value || captainInput.value === '0') errors.push('Choose a captain on the pitch.');
        if (!viceInput.value || viceInput.value === '0') errors.push('Choose a vice-captain on the pitch.');
        if (!nameInput.value.trim()) errors.push('Name your fantasy team.');
        saveButton.disabled = errors.length > 0;
        guidance.textContent = errors.length ? errors[0] : 'Your squad is ready. Save it to join the rankings.';
        guidance.classList.toggle('is-ready', errors.length === 0);
    }

    function filter() {
        const query = document.getElementById('player-search').value.trim().toLocaleLowerCase();
        const position = document.getElementById('position-filter').value;
        const team = document.getElementById('team-filter').value;
        let visible = 0;
        for (const card of cards) {
            const show = (!query || card.dataset.search.toLocaleLowerCase().includes(query)) &&
                (!position || card.dataset.position === position) && (!team || card.dataset.teamId === team);
            card.hidden = !show;
            if (show) visible++;
        }
        document.getElementById('visible-count').textContent = visible;
    }

    for (const card of cards) card.querySelector('input[type="checkbox"]').addEventListener('change', update);
    for (const id of ['player-search', 'position-filter', 'team-filter']) {
        document.getElementById(id).addEventListener(id === 'player-search' ? 'input' : 'change', filter);
    }
    nameInput.addEventListener('input', update);
    form.addEventListener('submit', event => { if (saveButton.disabled) event.preventDefault(); });
    update();
})();
