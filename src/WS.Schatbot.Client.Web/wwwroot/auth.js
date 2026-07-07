window.authStorage = {
    get: () => localStorage.getItem('auth_jwt'),
    set: (token) => localStorage.setItem('auth_jwt', token),
    remove: () => localStorage.removeItem('auth_jwt')
};
