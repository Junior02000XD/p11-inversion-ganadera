package bo.bovium.app.ui.login;

import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;
import android.view.inputmethod.EditorInfo;
import android.widget.EditText;

import androidx.annotation.NonNull;
import androidx.annotation.Nullable;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.ViewModelProvider;

import bo.bovium.app.R;
import bo.bovium.app.databinding.FragmentLoginBinding;

/**
 * Pantalla de inicio de sesión (RF-02). Al entrar bien, MainActivity reacciona a la sesión.
 */
public class LoginFragment extends Fragment {

    private FragmentLoginBinding binding;
    private LoginViewModel viewModel;

    @Nullable
    @Override
    public View onCreateView(@NonNull LayoutInflater inflater, @Nullable ViewGroup contenedor,
                             @Nullable Bundle estadoGuardado) {
        binding = FragmentLoginBinding.inflate(inflater, contenedor, false);
        return binding.getRoot();
    }

    @Override
    public void onViewCreated(@NonNull View vista, @Nullable Bundle estadoGuardado) {
        super.onViewCreated(vista, estadoGuardado);
        viewModel = new ViewModelProvider(this).get(LoginViewModel.class);

        binding.botonIngresar.setOnClickListener(v -> intentarIngresar());
        binding.campoContrasena.setOnEditorActionListener((v, actionId, evento) -> {
            if (actionId == EditorInfo.IME_ACTION_DONE) {
                intentarIngresar();
                return true;
            }
            return false;
        });
        viewModel.estado().observe(getViewLifecycleOwner(), this::mostrar);
    }

    private void intentarIngresar() {
        String correo = textoDe(binding.campoCorreo).trim();
        String contrasena = textoDe(binding.campoContrasena);

        binding.contenedorCorreo.setError(
                correo.isEmpty() ? getString(R.string.login_falta_correo) : null);
        binding.contenedorContrasena.setError(
                contrasena.isEmpty() ? getString(R.string.login_falta_contrasena) : null);
        if (correo.isEmpty() || contrasena.isEmpty()) return;

        viewModel.iniciarSesion(correo, contrasena);
    }

    private void mostrar(LoginViewModel.EstadoLogin estado) {
        if (binding == null) return;
        binding.botonIngresar.setEnabled(!estado.cargando);
        binding.indicadorCarga.setVisibility(estado.cargando ? View.VISIBLE : View.GONE);
        binding.textoError.setText(estado.error);
        binding.textoError.setVisibility(estado.error == null ? View.GONE : View.VISIBLE);
    }

    private static String textoDe(EditText campo) {
        return campo.getText() == null ? "" : campo.getText().toString();
    }

    @Override
    public void onDestroyView() {
        super.onDestroyView();
        binding = null;
    }
}
