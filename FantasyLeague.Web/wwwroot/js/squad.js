(() => {
    const form = document.getElementById('squad-form');
    if (!form) return;
    const cards = [...form.querySelectorAll('.player-option')];
    const byId = new Map(cards.map(card => [card.dataset.playerId, card]));
    const captain = document.getElementById('captain-id');
    const vice = document.getElementById('vice-id');
    const name = document.getElementById('TeamName');
    const guidance = document.getElementById('squad-guidance');
    const save = document.getElementById('save-squad');
    const positions = ['Forward', 'Midfielder', 'Defender', 'Goalkeeper'];
    const budget = Number(form.dataset.budget);
    const size = Number(form.dataset.size);
    const maxTeam = Number(form.dataset.maxTeam);
    const original = new Set(form.dataset.original.split(',').filter(Boolean));
    const freeTransfers = form.dataset.freeTransfers ? Number(form.dataset.freeTransfers) : null;
    const transfersUsed = Number(form.dataset.transfersUsed);
    const starters = new Set(form.dataset.starters.split(',').filter(Boolean));
    let bench = form.dataset.bench.split(',').filter(Boolean);

    const selected = () => cards.filter(card => card.querySelector('input').checked);
    const el = (tag, className, value) => {
        const item = document.createElement(tag);
        item.className = className;
        if (value !== undefined) item.textContent = value;
        return item;
    };
    const positionOf = id => byId.get(id)?.dataset.position;
    const validFormation = () => {
        const count = position => [...starters].filter(id => positionOf(id) === position).length;
        return starters.size === 11 && count('Goalkeeper') === 1 && count('Defender') >= 3 &&
            count('Midfielder') >= 2 && count('Forward') >= 1;
    };

    function seedLineup(picked) {
        if (picked.length !== size || starters.size || bench.length) return;
        const target = { Goalkeeper: 1, Defender: 3, Midfielder: 4, Forward: 3 };
        for (const position of positions) {
            picked.filter(card => card.dataset.position === position).slice(0, target[position])
                .forEach(card => starters.add(card.dataset.playerId));
        }
    }

    function renderPlayer(card, isStarter) {
        const id = card.dataset.playerId;
        const item = el('div', 'pitch-player');
        const badge = el('span', 'pitch-player-badge', card.dataset.teamShort || 'FC');
        badge.style.setProperty('--team-color', card.dataset.teamColor || '#28c7be');
        item.append(badge, el('span', 'pitch-player-name', card.dataset.playerName),
            el('span', 'pitch-player-price', `${Number(card.dataset.price).toFixed(1)} cr`));
        const actions = el('span', 'pitch-player-actions');
        if (isStarter) {
            for (const [label, input, other] of [['C', captain, vice], ['V', vice, captain]]) {
                const button = el('button', 'captain-choice', label);
                button.type = 'button';
                button.title = `${label === 'C' ? 'Captain' : 'Vice-captain'}: ${card.dataset.playerName}`;
                button.setAttribute('aria-label', `Set ${card.dataset.playerName} as ${label === 'C' ? 'captain' : 'vice-captain'}`);
                button.setAttribute('aria-pressed', String(input.value === id));
                if (input.value === id) button.classList.add('is-active');
                button.addEventListener('click', () => {
                    input.value = id;
                    if (other.value === id) other.value = '0';
                    update();
                });
                actions.append(button);
            }
        }
        const toggle = el('button', 'lineup-toggle', isStarter ? 'Bench' : 'Start');
        toggle.type = 'button';
        toggle.setAttribute('aria-label', `${isStarter ? 'Bench' : 'Start'} ${card.dataset.playerName}`);
        toggle.addEventListener('click', () => {
            if (isStarter) {
                starters.delete(id);
                if (captain.value === id) captain.value = '0';
                if (vice.value === id) vice.value = '0';
                bench.push(id);
            } else if (starters.size < 11) {
                bench = bench.filter(value => value !== id);
                starters.add(id);
            }
            update();
        });
        actions.append(toggle);
        if (!isStarter && card.dataset.position !== 'Goalkeeper') {
            for (const [label, shift] of [['↑', -1], ['↓', 1]]) {
                const button = el('button', 'bench-order', label);
                button.type = 'button';
                button.setAttribute('aria-label', `Move ${card.dataset.playerName} ${shift < 0 ? 'up' : 'down'} the substitute order`);
                button.addEventListener('click', () => {
                    const outfield = bench.filter(value => positionOf(value) !== 'Goalkeeper');
                    const index = outfield.indexOf(id);
                    const next = index + shift;
                    if (next >= 0 && next < outfield.length) {
                        [outfield[index], outfield[next]] = [outfield[next], outfield[index]];
                        bench = bench.filter(value => positionOf(value) === 'Goalkeeper').concat(outfield);
                        update();
                    }
                });
                actions.append(button);
            }
        }
        const remove = el('button', 'remove-pick', '×');
        remove.type = 'button';
        remove.setAttribute('aria-label', `Remove ${card.dataset.playerName}`);
        remove.addEventListener('click', () => {
            card.querySelector('input').checked = false;
            update();
        });
        actions.append(remove);
        item.append(actions);
        return item;
    }

    function update() {
        const picked = selected();
        const ids = new Set(picked.map(card => card.dataset.playerId));
        for (const id of starters) if (!ids.has(id)) starters.delete(id);
        bench = bench.filter(id => ids.has(id) && !starters.has(id));
        seedLineup(picked);
        for (const card of picked) {
            const id = card.dataset.playerId;
            if (!starters.has(id) && !bench.includes(id)) bench.push(id);
        }
        bench = bench.filter((id, index) => bench.indexOf(id) === index)
            .sort((a, b) => (positionOf(a) === 'Goalkeeper' ? 0 : 1) - (positionOf(b) === 'Goalkeeper' ? 0 : 1));
        if (!starters.has(captain.value)) captain.value = '0';
        if (!starters.has(vice.value)) vice.value = '0';

        const inputs = document.getElementById('lineup-inputs');
        inputs.replaceChildren();
        for (const [field, values] of [['StartingIds', [...starters]], ['BenchIds', bench]]) {
            for (const id of values) {
                const input = document.createElement('input');
                input.type = 'hidden'; input.name = field; input.value = id;
                inputs.append(input);
            }
        }
        const spent = picked.reduce((sum, card) => sum + Number(card.dataset.price), 0);
        const left = budget - spent;
        document.getElementById('count').textContent = picked.length;
        document.getElementById('starter-count').textContent = starters.size;
        document.getElementById('spent').textContent = spent.toFixed(1);
        const transferPreview = document.getElementById('transfer-preview');
        if (transferPreview && freeTransfers !== null) {
            const incoming = picked.filter(card => !original.has(card.dataset.playerId)).length;
            const total = transfersUsed + incoming;
            transferPreview.textContent = `${total} used, ${Math.max(0, total - freeTransfers) * 4} point hit`;
        }
        const leftElement = document.getElementById('left');
        leftElement.textContent = left.toFixed(1);
        leftElement.classList.toggle('is-over', left < 0);
        for (const card of cards) card.classList.toggle('is-selected', ids.has(card.dataset.playerId));

        const errors = [];
        if (picked.length !== size) errors.push(`Pick ${size} players (${picked.length} selected).`);
        for (const position of positions) {
            const total = picked.filter(card => card.dataset.position === position).length;
            const limit = Number(form.dataset[`limit${position}`]);
            if (total !== limit) errors.push(`${position}: ${total} of ${limit} selected.`);
            const group = picked.filter(card => starters.has(card.dataset.playerId) && card.dataset.position === position);
            document.getElementById(`c-${position}`).textContent = group.length;
            const line = form.querySelector(`[data-pitch-position="${position}"]`);
            line.replaceChildren(...group.map(card => renderPlayer(card, true)));
            if (position === 'Goalkeeper' && group.length === 0) line.append(el('div', 'pitch-empty-slot', '+'));
        }
        const benchArea = document.getElementById('bench-players');
        benchArea.replaceChildren(...bench.map((id, index) => {
            const slot = el('div', 'bench-slot');
            slot.append(el('span', 'bench-number', positionOf(id) === 'Goalkeeper' ? 'GK' : String(index)), renderPlayer(byId.get(id), false));
            return slot;
        }));
        if (left < 0) errors.push(`Your squad is ${Math.abs(left).toFixed(1)} credits over budget.`);
        const teamCounts = new Map();
        for (const card of picked) teamCounts.set(card.dataset.teamId, (teamCounts.get(card.dataset.teamId) || 0) + 1);
        if ([...teamCounts.values()].some(count => count > maxTeam)) errors.push(`Choose no more than ${maxTeam} players from one team.`);
        if (picked.some(card => card.dataset.active !== 'true')) errors.push('Remove unavailable players.');
        if (!validFormation()) errors.push('Set 11 starters: 1 GK, at least 3 DEF, 2 MID and 1 FWD.');
        if (bench.length !== 4 || positionOf(bench[0]) !== 'Goalkeeper' || bench.slice(1).some(id => positionOf(id) === 'Goalkeeper'))
            errors.push('Set one goalkeeper and three outfield substitutes.');
        if (captain.value === '0') errors.push('Choose a starting captain.');
        if (vice.value === '0') errors.push('Choose a starting vice-captain.');
        if (!name.value.trim()) errors.push('Name your fantasy team.');
        save.disabled = errors.length > 0;
        guidance.textContent = errors.length ? errors[0] : 'Your lineup is ready. Save it before the deadline.';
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
    for (const card of cards) card.querySelector('input').addEventListener('change', update);
    for (const id of ['player-search', 'position-filter', 'team-filter'])
        document.getElementById(id).addEventListener(id === 'player-search' ? 'input' : 'change', filter);
    name.addEventListener('input', update);
    form.addEventListener('submit', event => { if (save.disabled) event.preventDefault(); });
    update();
})();
