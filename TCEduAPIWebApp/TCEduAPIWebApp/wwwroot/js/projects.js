const uri = 'api/Projects';
const reqUri = 'api/ProjectRequests';
let projects = [];
function getHeaders() {
    const token = localStorage.getItem('accessToken');
    return {
        'Accept': 'application/json',
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${token}`
    };
}

function handleUnauthorized(response) {
    if (response.status === 401)
    {
        logout();
        throw new Error('Unauthorized');
    }
    return response;
}

function getProjects() {
    fetch(uri, { headers: getHeaders() })
        .then(handleUnauthorized).then(response => response.json()).then(data => _displayProjects(data))
                                                                   .catch(error => console.error('Unable to get projects', error));
}

function addProject() {
    const addTitleTextbox = document.getElementById('add-title');
    const addDescTextbox = document.getElementById('add-description');

    const project = {
        name: addTitleTextbox.value.trim(),
        description: addDescTextbox.value.trim()
    };

    fetch(uri, {
        method: 'POST',
        headers: getHeaders(),
        body: JSON.stringify(project)
    })
        .then(handleUnauthorized).then(response => response.json())
        .then(() => {
            getProjects();
            addTitleTextbox.value = '';
            addDescTextbox.value = '';
        }).catch(error => console.error('Unable to add project', error));
}

function applyToProject(projectId) {
    fetch(`${reqUri}/${projectId}/apply`, {
        method: 'POST',
        headers: getHeaders()
    }).then(handleUnauthorized).then(response => response.json())
        .then(data => {
            alert(data.message);
            getProjects();
        }).catch(error => console.error('Unable to apply', error));
}

function deleteProject(id) {
    fetch(`${uri}/${id}`, {
        method: 'DELETE',
        headers: getHeaders()
    }).then(handleUnauthorized).then(() => getProjects()).catch(error => console.error('Unable to delete project', error));
}

function displayEditForm(id) {
    const project = projects.find(p => p.id === id);
    document.getElementById('edit-id').value = project.id;
    document.getElementById('edit-title').value = project.name;
    document.getElementById('edit-description').value = project.description || '';
    document.getElementById('editForm').style.display = 'block';
}

function updateProject() {
    const projectId = document.getElementById('edit-id').value;
    const project = {
        id: parseInt(projectId, 10),
        name: document.getElementById('edit-title').value.trim(),
        description: document.getElementById('edit-description').value.trim()
    };

    fetch(`${uri}/${projectId}`, {
        method: 'PUT',
        headers: getHeaders(),
        body: JSON.stringify(project)
    })
        .then(handleUnauthorized)
        .then(() => {
            getProjects();
            closeInput();
        })
        .catch(error => console.error('Unable to update project', error));

    return false;
}

function closeInput() {
    document.getElementById('editForm').style.display = 'none';
}

function _displayProjects(data) {
    const tBody = document.getElementById('projects-table');
    tBody.innerHTML = '';

    data.forEach(project => {
        let tr = tBody.insertRow();
        tr.insertCell(0).innerText = project.name;
        tr.insertCell(1).innerText = project.description || '';

        let tdActions = tr.insertCell(2);

        if (project.role === 'QAMentor') {
            let editButton = document.createElement('button');
            editButton.innerText = 'Edit';
            editButton.onclick = () => displayEditForm(project.id);

            let deleteButton = document.createElement('button');
            deleteButton.innerText = 'Delete';
            deleteButton.onclick = () => deleteProject(project.id);
            deleteButton.style.marginLeft = "5px";

            tdActions.appendChild(editButton);
            tdActions.appendChild(deleteButton);
        }
        else if (project.role === null)
        {
            let joinBtn = document.createElement('button');
            joinBtn.innerText = 'Send join request';
            joinBtn.onclick = () => applyToProject(project.id);
            tdActions.appendChild(joinBtn);
        }
        else
        {
            tdActions.innerText = 'Member';
        }
    });

    projects = data;
}